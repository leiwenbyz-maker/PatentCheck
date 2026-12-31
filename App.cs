using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System.Text;
using System.Net;
using Microsoft.Win32;
using System.Windows.Input;
using System.Runtime.InteropServices;
[assembly: AssemblyProduct("PatentCheck 专利质检助手")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyCompany("ravenzeng")]
[assembly: AssemblyCopyright("© ravenzeng")]
namespace PatentCheck{
public partial class App{
    public const string Demo=@"权利要求书
1. 一种信号处理方法，其特征在于，获取原始信号，基于所述原始信号生成目标信号。
2. 根据权利要求1所述的方法，其特征在于，提取所述目标信号的特征向量。
3. 根据权利要求1或2所述的方法，其特征在于，根据所述特征向量确定该信号的类别。
4. 根据权利要求2或3所述的方法，其特征在于，仅保存所述目标信号。
说明书
背景技术
[0001] 部分传感器的采样误差随温度变化。
发明内容
[0002] 本申请用于解决现有技术中采样误差大的问题。
具体实施方式
[0003] 如图1所示，第一部件1与第二部件2相连。
[0004] 所述第一部件2连接至采样模块3。
[0005] 根据交底书，发明人建议此处补充图示。
[0006] 如权利要求1所述的方法能够彻底解决上述问题。
[0007] S101，获取原始信号。
[0008] S103，生成目标信号。
说明书摘要
本申请公开一种信号处理方法。获取原始信号，基于原始信号生成目标信号，提取目标信号的特征向量，根据特征向量确定信号的类别。";
    Window w;
    Config cfg=new Config();
    List<Source> docs=new List<Source>();
    List<Review> checks=new List<Review>();
    HashSet<Finding> ignored=new HashSet<Finding>();
    bool locked,busy;
    string[] command;
    T C<T>(string id)where T:class{return w.FindName(id) as T;}
    Button Btn(string s){return C<Button>(s);}
    TextBlock T(string s){return C<TextBlock>(s);}
    ComboBox Files{get{return C<ComboBox>("Files");}}
    ComboBox Cat{get{return C<ComboBox>("Category");}}
    ComboBox Level{get{return C<ComboBox>("Level");}}
    ListBox List{get{return C<ListBox>("Results");}}
    Review Now{get{return checks.ElementAtOrDefault(Files.SelectedIndex);}}
    public App(string[] args){
        command=args;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(stream);
        w.Height=Math.Min(w.Height,SystemParameters.WorkArea.Height-12);
        w.Width=Math.Min(w.Width,SystemParameters.WorkArea.Width-12);
        Btn("Import").Click+=(a,b)=>{var d=new OpenFileDialog{Filter="Word 或文本|*.docx;*.txt",Multiselect=true};if(d.ShowDialog(w)==true)Open(d.FileNames);};
        Btn("Word").Click+=(a,b)=>ReadWord();
        Btn("Paste").Click+=(a,b)=>Paste();
        Btn("Example").Click+=(a,b)=>Sample();
        BindWords();BindPolicy();
        Btn("Claims").Click+=(a,b)=>Check(true);
        Btn("Spec").Click+=(a,b)=>Check(false);
        Btn("Help").Click+=(a,b)=>Msg("PatentCheck 1.4   ·   开发者 ravenzeng\n\n内部质检稿允许保留批注和修订。客户确认稿列为复核，正式递交稿列为重点。请导入保存的 DOCX 核对文档属性。\n\n“检查设置”可更改篇幅提醒和部分规则，填 0 可关闭相应阈值。申请类型不确定时可手动指定。\n\n浅蓝色“待核”表示存在简称、词语边界或指代不确定，可对照原句复核。橙色“复核”表示存在疑似问题。\n\n优先读取每节页眉，不限定各部分的排列顺序。无有效页眉时按正文推断。检查说明书时同时统计摘要，标点、英文字母和数字逐个计入，空白和独立标题不计。\n\n先选择来源，再点“检查权利要求”或“检查说明书”。\n\n读取当前 Word 支持未保存正文。重新检查会读取当前活动文档，请保持同一文件处于活动状态。导入文件按磁盘版本重新读取。粘贴片段可手动指定类型。\n\n支持 .docx 和 UTF-8 文本，批量选择时对各文件分别检查，使用下拉框切换。双击结果或点定位可在已打开的同一 Word 文档中选中原文。单击查看上下文。导出会包含原句，请妥善保存。\n\n点检查来源右侧的“禁用词汇表”，再选择“权利要求词汇表”或“说明书词汇表”，即可搜索、添加、编辑或删除词条。点“保存并返回”后生效。词库按权要、说明书分开保存。重点是检查优先级，命中不代表一定违规。常规插入、删除修订按修改后正文读取。复杂编号、跨段修订、图像、公式、脚注及文本框请另行核对。程序不判断实质充分公开。\n\n词库位置  "+Config.Folder);
        Btn("Export").Click+=(a,b)=>Export();
        Btn("Ignore").Click+=(a,b)=>{var f=List.SelectedItem as Finding;if(f!=null){ignored.Add(f);Filter();}};
        Btn("Locate").Click+=(a,b)=>Locate();
        Files.SelectionChanged+=(a,b)=>{if(!locked)Display();};
        Level.SelectionChanged+= (a,b)=>{if(!locked)Filter();};
        Cat.SelectionChanged+=(a,b)=>{if(!locked)Filter();};
        List.SelectionChanged+=(a,b)=>Evidence();
        List.MouseDoubleClick+=(a,b)=>{if(Btn("Locate").IsEnabled)Locate();};
        w.PreviewDragOver+=(a,b)=>{if(b.Data.GetDataPresent(DataFormats.FileDrop)){b.Effects=DragDropEffects.Copy;b.Handled=true;}};
        w.PreviewDrop+=(a,b)=>{if(!busy&&editor==null&&b.Data.GetDataPresent(DataFormats.FileDrop)){b.Handled=true;Open((string[])b.Data.GetData(DataFormats.FileDrop));}};
        w.Loaded+=(a,b)=>{
            try{cfg=Config.Load();}catch(Exception ex){Msg("本地词库读取失败，暂用默认词库。"+ex.Message);}
            RefreshPolicy();if(command.Length>0)Open(command);};
        Display();
    }
    void Msg(string s){MessageBox.Show(w,s,"PatentCheck",MessageBoxButton.OK,MessageBoxImage.Information);}
    void Status(string s){T("Status").Text=s;T("Status").ToolTip=s;}
    void Busy(bool b){
        busy=b;C<Grid>("Root").IsEnabled=!b;
        Mouse.OverrideCursor=b?Cursors.Wait:null;
        if(b)Status("正在本机读取并检查，请稍候");
    }
    async void Open(string[] files){
        if(busy)return;
        Busy(true);
        try{
            var parts=new List<Source>();var errors=new List<string>();
            await Task.Run(()=>{foreach(string path in files.Distinct(StringComparer.OrdinalIgnoreCase)){
                if(System.IO.Path.GetFileName(path).StartsWith("~$"))continue;
                try{parts.Add(Source.FileDoc(path));}catch(Exception ex){errors.Add(System.IO.Path.GetFileName(path)+"  "+ex.Message);}
            }});
            if(parts.Count>0)Load(parts);else Status("未导入新文件");
            if(errors.Count>0)Msg("以下文件未导入\n"+string.Join("\n",errors.Take(10)));
        }finally{Busy(false);}
    }
    void ReadWord(){try{Load(new List<Source>{Source.Current()});}catch(Exception ex){Msg("无法读取活动文档。请打开 Microsoft Word 正文，退出对话框后重试，或导入 .docx。\n"+ex.Message);}}
    void Sample(){var d=Source.Paste(Demo,0);d.Name="内置示例 · 信号处理方法";Load(new List<Source>{d});}
    void Load(List<Source> s){
        docs=s;checks.Clear();ignored.Clear();locked=true;
        Files.ItemsSource=null;Files.ItemsSource=docs;Files.SelectedIndex=0;Files.Visibility=Visibility.Visible;T("Hint").Visibility=Visibility.Collapsed;
        locked=false;Display();
    }
    async void Check(bool claims){
        if(busy)return;
        if(docs.Count==0){Msg("请先读取当前 Word、导入文件或粘贴文本。");return;}
        int idx=Files.SelectedIndex;
        Busy(true);
        try{
            var live=docs[0].WordName!=null?Source.Current():null;
            if(live!=null&&live.WordName!=docs[0].WordName)throw new Exception("Word 活动文件已变化，请重新点击“读取当前 Word”。");
            var results=new List<Review>();var errors=new List<string>();
            await Task.Run(()=>{foreach(var d in docs){
                try{
                    Source s=live??(d.Path==null?d:Source.FileDoc(d.Path));
                    results.Add(Review.Run(s,claims,cfg));
                }catch(Exception ex){errors.Add(d.Name+"  "+ex.Message);var r=new Review{Doc=d,IsClaim=claims};r.Notes.Add("检查未完成 · "+ex.Message);results.Add(r);}
            }});
            checks=results;ignored.Clear();locked=true;Files.ItemsSource=null;Files.ItemsSource=checks;Files.SelectedIndex=Math.Max(idx,0);locked=false;Display();
            if(errors.Count>0)Msg("以下检查未完成\n"+string.Join("\n",errors.Take(8)));
        }catch(Exception ex){Status("未完成检查，已保留上一次结果");Msg(ex.Message);}finally{Busy(false);}
    }
    void Display(){
        var r=Now;locked=true;
        var cats=new List<string>{"所有检查项"};
        if(r!=null)cats.AddRange(r.Items.Select(x=>x.Topic).Distinct());
        Cat.ItemsSource=cats;Cat.SelectedIndex=0;Level.SelectedIndex=0;locked=false;
        Btn("Export").IsEnabled=checks.Count>0;
        Filter();
    }
    void Filter(){
        var r=Now;
        var rows=(r==null?new List<Finding>():r.Items).Where(x=>!ignored.Contains(x)).ToList();
        var selected=rows.Where(x=>(Level.SelectedIndex<=0||x.Severity==Level.SelectedIndex-1)&&(Cat.SelectedIndex<=0||x.Topic==(string)Cat.SelectedItem)).ToList();
        List.ItemsSource=selected;
        C<StackPanel>("Empty").Visibility=selected.Count==0?Visibility.Visible:Visibility.Collapsed;
        if(selected.Count>0){List.SelectedIndex=0;List.ScrollIntoView(selected[0]);}
        Evidence();
        bool error=r!=null&&r.Notes.Any(x=>x.StartsWith("检查未完成"));
        T("Count").Text=r==null?"检查结果":r.Title+"   ·   "+(error?"未完成":rows.Count+" 条   重点 "+rows.Count(v=>v.Severity==0)+"  复核 "+rows.Count(v=>v.Severity==1)+"  提示 "+rows.Count(v=>v.Severity==2)+"  待核 "+rows.Count(v=>v.Severity==3));
        T("AbstractCount").Text=r==null||error?"":r.Profile+"   ·   "+(r.IsClaim?r.Blocks.Count+" 项 / "+r.ClaimLength+" 字":r.AbstractStatus);
        T("AbstractCount").ToolTip=T("AbstractCount").Text;
        T("AbstractCount").Foreground=r!=null&&r.AbstractLength>300?Brushes.Firebrick:Brushes.Teal;
        T("EmptyTitle").Text=r==null?(docs.Count==0?"从一份申请文件开始":"已载入 "+docs.Count+" 份文档"):error?"未完成检查":rows.Count>0?"当前筛选无结果":"没有待处理的命中项";
        T("EmptyTip").Text=r==null?(docs.Count==0?"支持拖入多份 DOCX 或 TXT，每份文件单独检查。也可以先载入示例。":"点击右上方的“检查权利要求”或“检查说明书”开始。"):error?string.Join(" ",r.Notes):"请结合原文复核。离线规则无法判断全部语义和附图内容。";
        Status(r==null?(Files.SelectedIndex>=0&&Files.SelectedIndex<docs.Count&&docs[Files.SelectedIndex].HeaderInfo!=""?docs[Files.SelectedIndex].HeaderInfo:"本地只读   ·   不上传正文   ·   不识别附图图像"):(r.IsClaim?"识别 "+r.Blocks.Count+" 项权利要求":"识别 "+r.Spec.Select(p=>p.Index).Distinct().Count()+" 段说明书正文")+"   ·   "+r.MarkCount+" 个候选标号   ·   忽略 "+r.Items.Count(x=>ignored.Contains(x))+" 条   ·   "+string.Join("   ·   ",r.Notes)+"   图片未检查");
    }
    void Evidence(){
        var f=List.SelectedItem as Finding;
        var box=C<RichTextBox>("Evidence");
        box.Document.Blocks.Clear();box.Document.PagePadding=new Thickness(2);
        Btn("Ignore").IsEnabled=f!=null;
        Btn("Locate").IsEnabled=f!=null&&f.P.Index>0&&Now!=null&&(Now.Doc.WordName!=null||Now.Doc.Path!=null&&Now.Doc.Path.EndsWith(".docx",StringComparison.OrdinalIgnoreCase));
        T("Detail").Text=f==null?"选择结果查看原文。检查不会修改或保存源文件。":f.Detail;
        if(f==null)return;
        var line=new Paragraph{Margin=new Thickness(2)};
        string s=f.P.Full;int at=Math.Min(f.Offset,s.Length),len=Math.Min(f.Key.Length,s.Length-at);
        int left=Math.Max(0,at-95),end=Math.Min(s.Length,at+len+145);
        line.Inlines.Add(new Bold(new Run(f.Location+"    ")));
        line.Inlines.Add(new Run(s.Substring(left,at-left)));
        line.Inlines.Add(new Run(s.Substring(at,len)){Background=f.Severity==3?new SolidColorBrush(Color.FromRgb(218,237,253)):Brushes.Khaki});
        line.Inlines.Add(new Run(s.Substring(at+len,end-at-len)));
        box.Document.Blocks.Add(line);
        if(f.Other!=null)box.Document.Blocks.Add(new Paragraph(new Run("对照  "+f.Other.Place+"    "+f.Other.Full)){Margin=new Thickness(2)});
        box.ScrollToHome();
    }
    void Locate(){
        var f=List.SelectedItem as Finding;if(f==null)return;
        try{Source.Jump(Now.Doc,f.P,f.Key,f.Offset);}catch(Exception ex){Msg("请确认同一原文已在 Word 中打开。\n"+ex.Message);}
    }
    Window Dialog(string title,int width,int height){
        var d=new Window{Title=title,Width=width,Height=height,Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=w.FontFamily,FontSize=14,MinWidth=620,MinHeight=420,Background=Brushes.White};
        d.Resources=w.Resources;
        d.Height=Math.Min(height,SystemParameters.WorkArea.Height-16);
        d.Width=Math.Min(width,SystemParameters.WorkArea.Width-16);
        return d;
    }
    Button Action(string label,bool primary=false){
        var b=new Button{Content=label};
        if(primary){b.Background=new SolidColorBrush(Color.FromRgb(8,123,112));b.Foreground=Brushes.White;}return b;
    }
    TextBox Edit(string text){
        return new TextBox{Text=text,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(10),Margin=new Thickness(0,10,0,12),BorderBrush=Brushes.LightSlateGray};
    }
    void Paste(){
        var d=Dialog("粘贴原文",780,565);
        var root=new DockPanel{Margin=new Thickness(20)};d.Content=root;
        var mode=new ComboBox{ItemsSource=new[]{"自动识别章节","仅权利要求","仅说明书","仅说明书摘要"},SelectedIndex=0,Height=34};
        var box=Edit("");
        if(docs.Count==1&&docs[0].Name=="粘贴文本"){box.Text=string.Join("\r\n",docs[0].Lines.Select(p=>p.Text));mode.SelectedIndex=docs[0].Mode==4?3:docs[0].Mode;}
        var ok=Action("载入文本",true);ok.HorizontalAlignment=HorizontalAlignment.Right;
        DockPanel.SetDock(mode,Dock.Top);DockPanel.SetDock(ok,Dock.Bottom);root.Children.Add(mode);root.Children.Add(ok);root.Children.Add(box);
        ok.Click+=(a,b)=>{try{Load(new List<Source>{Source.Paste(box.Text,mode.SelectedIndex==3?4:mode.SelectedIndex)});d.Close();}catch(Exception ex){MessageBox.Show(d,ex.Message);}};
        d.Loaded+=(a,b)=>{box.Focus();box.SelectAll();};d.ShowDialog();
    }
    void Export(){
        var save=new SaveFileDialog{Filter="文本报告|*.txt",FileName="专利质检-"+checks[0].Title+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt"};
        if(save.ShowDialog(w)!=true)return;
        try{
            if(docs.Any(x=>String.Equals(x.Path??x.WordName,save.FileName,StringComparison.OrdinalIgnoreCase)))throw new Exception("请选择不同于原件的文件名。");
            var text=new StringBuilder("PatentCheck 1.4  本地规则检查  "+DateTime.Now+"\r\n含原文，请妥善保管。检查未覆盖图像及完整语义。\r\n");
            foreach(var r in checks){
                text.AppendLine("\r\n"+r.Doc.Name+"   "+r.Title+"   待处理 "+r.Items.Count(x=>!ignored.Contains(x))+" 条   "+string.Join("，",r.Notes));
                foreach(var f in r.Items.Where(i=>!ignored.Contains(i))){
                    text.AppendLine("\r\n["+f.Level+"]  "+f.Location+"  "+f.Topic+"  "+f.Summary);text.AppendLine(f.Detail);text.AppendLine(f.P.Full);
                    if(f.Other!=null)text.AppendLine("对照  "+f.Other.Place+"  "+f.Other.Full);
                }
            }
            File.WriteAllText(save.FileName,text.ToString(),Encoding.UTF8);Status("已导出全部文件的未忽略结果，含原文，请妥善保管。");
        }catch(Exception ex){Msg(ex.Message);}
    }
    [STAThread]public static void Main(string[] args){
        var application=new Application();
#if TEST
        if(args.Length==2&&args[0]=="--test"){Tests.Run(args[1]);return;}
#endif
        try{var app=new App(args);application.Run(app.w);}catch(Exception ex){MessageBox.Show(ex.Message,"PatentCheck");}
    }
#if TEST
    public void Inspect(string target){
        Sample();checks.Add(Review.Run(docs[0],false,cfg));Display();
        Render(target,1090,745);
        string folder=Path.GetDirectoryName(target);
        Render(Path.Combine(folder,"small.png"),903,570);
        Btn("Rules").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Render(Path.Combine(folder,"words.png"),1090,745);
        if(page!=1||Rows.Items.Count!=204)throw new Exception("Spec entry");
        Search.Text="发明人";
        Rows.SelectedItem=Active.Rows.First(t=>t.Value=="发明人");
        B("Edit").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Render(Path.Combine(folder,"edit.png"),903,570);
        if(Input.Text!="发明人")throw new Exception("Edit entry");
        Input.Text="质检临时测试词";Grade.SelectedIndex=1;B("Add").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(Active.Rows.All(t=>t.Value!="质检临时测试词"||t.Grade!=1))throw new Exception("Edit");
        Input.Text="甲测试词\r\n乙测试词\r\n甲测试词";
        B("Add").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Search.Text="测试词";
        if(Rows.Items.Count!=3)throw new Exception("Batch");
        Rows.SelectAll();B("Remove").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(Rows.Items.Count!=0)throw new Exception("Delete");
        B("Undo").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(Active.Find("测试词",-1).Count!=3)throw new Exception("Undo");
        B("ClaimsTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(page!=0||Active.Find("测试词",-1).Count!=0)throw new Exception("Tab state");
        Input.Text="权要独立测试";
        B("Save").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var saved=Config.Load();
        if(editor!=null||!saved.Claims.Strong.Contains("权要独立测试")||!saved.Spec.Strong.Contains("甲测试词")||!saved.Spec.Review.Contains("质检临时测试词")||Lexicon.Words(saved.Spec.Strong).Contains("发明人"))throw new Exception("Save");
        Btn("Rules").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));B("ClaimsTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(page!=0||Active.Find("权要独立测试",0).Count!=1)throw new Exception("Reopen");
        Back();
        checks.Add(Review.Run(docs[0],false,cfg));Display();
        Btn("Rules").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(page!=1||B("SpecTab").Content.ToString()!="说明书词汇表"||B("ClaimsTab").Content.ToString()!="权利要求词汇表")throw new Exception("Wrong tabs");
        Back();
        var input=Source.Paste("1.一种驱动装置，其特征在于，包括第一电机、第二电机以及支架。\n2.根据权利要求1所述的驱动装置，其特征在于，所述电机固定安装于所述支架。\n3.根据权利要求1所述的驱动装置，其特征在于，所述第三电机与所述第一电机同轴设置。\n4.根据权利要求1所述的驱动装置，其特征在于，所述支架的侧璧设有导向槽。",1);
        input.Name="质检示例 · 驱动装置";
        Load(new List<Source>{input});checks.Add(Review.Run(input,true,new Config()));Display();
        List.SelectedItem=Now.Items.First(f=>f.Severity==3);
        Render(Path.Combine(folder,"review.png"),1040,685);
        Level.SelectedIndex=4;
        if(List.Items.Count!=1||((Finding)List.SelectedItem).Level!="待核")throw new Exception("Filter");
        TypeBox.SelectedIndex=2;ModeBox.SelectedIndex=2;
        if(checks.Count!=0||cfg.Settings.Type!=2||cfg.Settings.Mode!=2||Btn("Export").IsEnabled)throw new Exception("Policy reset");
        var pop=new Window{Resources=w.Resources};
        var grid=BuildOptions(pop);
        RenderGrid(grid,Path.Combine(folder,"settings.png"),625,522);
        var panel=(StackPanel)((ScrollViewer)grid.Children[0]).Content;
        var limits=(System.Windows.Controls.Primitives.UniformGrid)panel.Children[2];
        var entry=(TextBox)((StackPanel)limits.Children[1]).Children[1];
        var ok=(Button)((DockPanel)grid.Children[1]).Children[0];
        entry.Text="-2";ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(cfg.Settings.FirstLimit!=450)throw new Exception("validation");
        entry.Text="480";ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var persisted=Config.Load();
        if(persisted.Settings.FirstLimit!=480||persisted.Settings.Type!=2||persisted.Settings.Mode!=2||!persisted.Claims.Strong.Contains("权要独立测试"))throw new Exception("Settings UI save");
        Console.WriteLine("PASS settings change, validation and persistence");
        Console.WriteLine("PASS vocabulary UI search, batch, edit, undo, save, reload, two tabs");
    }
    void Render(string target,int width,int height){
        RenderGrid(C<Grid>("Root"),target,width,height);
    }
    void RenderGrid(Grid g,string target,int width,int height){
        g.Measure(new Size(width,height));g.Arrange(new Rect(0,0,width,height));g.UpdateLayout();
        var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(g);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var fs=File.Create(target))png.Save(fs);
    }

#endif
}
}
