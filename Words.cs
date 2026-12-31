using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Input;

namespace PatentCheck {
public sealed class TermRow {
    public static readonly string[] Labels={"重点提醒","结合语境复核","个人习惯提示","例外短语"};
    public int Grade{get;private set;}
    public string Value{get;private set;}
    public string Label{get{return Labels[Grade];}}
    public string Brush{get{return new[]{"#B33630","#985907","#225F9D","#077668"}[Grade];}}
    public TermRow(string value,int grade){Value=value;Grade=grade;}
}
public sealed class WordTable {
    public List<TermRow> Rows=new List<TermRow>();
    public bool Patterns;
    public WordTable(Lexicon lex){
        Patterns=lex.Patterns;
        int i=0;
        foreach(var col in lex.List()){
            foreach(var s in Lexicon.Words(col))Rows.Add(new TermRow(s,i));
            i++;
        }
    }
    public Lexicon ToLexicon(){
        string[] lists=Enumerable.Range(0,4).Select(level=>string.Join("\r\n",Rows.Where(r=>r.Grade==level).Select(r=>r.Value))).ToArray();
        return new Lexicon{Strong=lists[0],Review=lists[1],Style=lists[2],Ignore=lists[3],Patterns=Patterns};
    }
    public List<TermRow> Find(string text,int grade){
        text=text.Trim();
        return Rows.Where(t=>(grade<0||t.Grade==grade)&&t.Value.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0).ToList();
    }
    public List<TermRow> Change(string raw,int grade,TermRow old){
        if(grade<0||grade>3)throw new Exception("请选择提醒等级。");
        var terms=Lexicon.Words(raw);
        if(terms.Length==0)throw new Exception("请先输入词条。");
        if(old!=null&&terms.Length!=1)throw new Exception("一次只能编辑一个词条。批量添加请先取消编辑。");
        if(terms.Any(t=>t.Length>160))throw new Exception("单条最多 160 个字符，请检查是否需要换行。");
        var existing=new HashSet<string>(Rows.Where(r=>r!=old).Select(r=>r.Value),StringComparer.OrdinalIgnoreCase);
        var added=terms.Where(t=>!existing.Contains(t)).Select(t=>new TermRow(t,grade)).ToList();
        if(added.Count==0)throw new Exception("词条已存在。可搜索后点“编辑选中”更改等级。");
        if(Rows.Count(t=>t!=old&&t.Grade==grade)+added.Count>2500)throw new Exception("每个等级最多保存 2500 条。");
        int at=old==null?0:Rows.IndexOf(old);
        if(at<0)throw new Exception("所选词条已变化，请重新选择。");
        if(old!=null)Rows.RemoveAt(at);
        Rows.InsertRange(at,added);return added;
    }
}
public partial class App{
    Grid editor;
    WordTable[] tables;
    int page;
    bool refreshing,applying;
    TermRow editing;
    List<KeyValuePair<int,Lexicon>> history=new List<KeyValuePair<int,Lexicon>>();
    T Q<T>(string id) where T:class{return editor.FindName(id) as T;}
    Button B(string id){return Q<Button>(id);}
    TextBlock Label(string id){return Q<TextBlock>(id);}
    TextBox Input{get{return Q<TextBox>("Value");}}
    TextBox Search{get{return Q<TextBox>("Search");}}
    ListBox Rows{get{return Q<ListBox>("Rows");}}
    ComboBox Grade{get{return Q<ComboBox>("Grade");}}
    ComboBox FilterBox{get{return Q<ComboBox>("Filter");}}
    CheckBox Pattern{get{return Q<CheckBox>("Pattern");}}
    WordTable Active{get{return tables[page];}}
    void BindWords(){
        Btn("Rules").Click+=(a,b)=>ShowWords(Now!=null&&Now.IsClaim?0:1,"");
        w.Closing+=(a,b)=>{if(editor!=null&&!CanExit())b.Cancel=true;};
        w.PreviewKeyDown+=(a,b)=>{
            if(editor==null)return;
            if(b.Key==Key.S&&Keyboard.Modifiers==ModifierKeys.Control){b.Handled=true;SaveWords();}
            else if(b.Key==Key.Escape&& !Grade.IsDropDownOpen&&!FilterBox.IsDropDownOpen){b.Handled=true;Back();}
        };
    }
    void Notice(string msg,bool error=false){
        Label("Notice").Text=msg;
        Label("Notice").Foreground=error?Brushes.Firebrick:Brushes.Teal;
        B("Undo").IsEnabled=history.Count>0;
    }
    void ShowWords(int target,string keyword){
        if(editor!=null)return;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Words.xaml"))editor=(Grid)XamlReader.Load(stream);
        history.Clear();tables=new[]{new WordTable(cfg.Claims),new WordTable(cfg.Spec)};
        var host=C<ContentControl>("VocabularyHost");
        foreach(UIElement x in C<Grid>("Root").Children)if(x!=host)x.IsEnabled=false;
        host.Content=editor;host.Visibility=Visibility.Visible;
        Grade.ItemsSource=TermRow.Labels;
        FilterBox.ItemsSource=new[]{"全部等级"}.Concat(TermRow.Labels).ToList();
        B("ClaimsTab").Click+=(a,b)=>Switch(0);
        B("SpecTab").Click+=(a,b)=>Switch(1);
        Search.TextChanged+=(a,b)=>{if(!refreshing)RefreshWords();};
        FilterBox.SelectionChanged+=(a,b)=>{if(!refreshing)RefreshWords();};
        B("ClearSearch").Click+=(a,b)=>{Search.Text="";FilterBox.SelectedIndex=0;Search.Focus();};
        Rows.SelectionChanged+=(a,b)=>SelectedWords();
        B("Add").Click+=(a,b)=>ApplyWords();
        B("CancelEdit").Click+=(a,b)=>{ClearEdit();Notice("已取消本次编辑。");};
        B("Edit").Click+=(a,b)=>EditWord();
        Rows.MouseDoubleClick+=(a,b)=>{if(Rows.SelectedItems.Count==1)EditWord();};
        B("Remove").Click+=(a,b)=>RemoveWords();
        B("Undo").Click+=(a,b)=>UndoWords();
        B("Reset").Click+=(a,b)=>{
            if(!FreeEditor()||!Confirm("恢复当前词汇表的默认内容？保存之前可以撤销。"))return;
            Remember();tables[page]=new WordTable(Lexicon.Default(page==0));ViewPage(page,"");
            Notice("已恢复本表默认内容。点“保存并返回”生效。");
        };
        Pattern.Click+=(a,b)=>{Remember();Active.Patterns=Pattern.IsChecked==true;Notice("附加检查已调整，尚未保存。");};
        B("Back").Click+=(a,b)=>Back();
        B("Save").Click+=(a,b)=>SaveWords();
        ViewPage(target,keyword);
        Notice("选择词条后可编辑或删除。保存后生效，原文不会被修改。");
        Search.Focus();
    }
    void ViewPage(int index,string key){
        page=index;refreshing=true;
        var tabs=new[]{B("ClaimsTab"),B("SpecTab")};
        for(int i=0;i<2;i++){
            tabs[i].Background=i==page?Brushes.White:new SolidColorBrush(Color.FromRgb(37,68,95));
            tabs[i].Foreground=i==page?new SolidColorBrush(Color.FromRgb(8,101,95)):Brushes.White;
            tabs[i].BorderBrush=i==page?Brushes.White:Brushes.SlateGray;
        }
        Pattern.IsChecked=Active.Patterns;
        Label("PatternText").Text=page==0?"检查引用说明书或附图的句式，以及疑似错字和重复表达":"检查权项编号、联系方式、身份标识、路径、密钥、草稿标记及背景文献号";
        Search.Text=key;FilterBox.SelectedIndex=0;
        ClearEdit();refreshing=false;RefreshWords();
        if(key!="")SelectRow(Active.Rows.FirstOrDefault(x=>String.Equals(x.Value,key,StringComparison.OrdinalIgnoreCase)));
    }
    void RefreshWords(){
        var result=Active.Find(Search.Text,FilterBox.SelectedIndex-1);
        Label("Num").Text=result.Count+" / "+Active.Rows.Count+" 条";
        Label("None").Visibility=result.Count==0?Visibility.Visible:Visibility.Collapsed;
        Rows.ItemsSource=result;
        if(result.Count>0)Rows.ScrollIntoView(result[0]);SelectedWords();
    }
    void SelectedWords(){
        int n=Rows.SelectedItems.Count;
        B("Edit").IsEnabled=n==1;B("Remove").IsEnabled=n>0;
        Label("Count").Text=n==0?"按 Ctrl 或 Shift 多选":"已选 "+n+" 条";
    }
    void SelectRow(TermRow item){
        if(item!=null&&Rows.Items.Contains(item)){Rows.SelectedItem=item;Rows.ScrollIntoView(item);}
    }
    void Remember(){
        if(history.Count>=30)history.RemoveAt(0);
        history.Add(new KeyValuePair<int,Lexicon>(page,Active.ToLexicon()));
    }
    void Switch(int to){
        if(to==page||!FreeEditor())return;
        ViewPage(to,"");Notice(history.Count==0?"两个词汇表分别维护。":"切换前的更改已保留，点“保存并返回”一起保存。");
    }
    bool Draft(){return editing==null?!string.IsNullOrWhiteSpace(Input.Text):Input.Text!=editing.Value||Grade.SelectedIndex!=editing.Grade;}
    bool FreeEditor(){
        if(Draft()){Notice("请先添加或应用右侧内容。放弃输入可清空文本或取消编辑。",true);Input.Focus();return false;}
        return true;
    }
    void ClearEdit(){
        editing=null;Input.Text="";Grade.SelectedIndex=0;
        B("CancelEdit").Visibility=Visibility.Collapsed;
        B("Add").Content="＋  添加词条";
        Label("EditorTitle").Text="新增词条";Label("Instruction").Text="每行一个，可一次粘贴多个词条。";
    }
    void EditWord(){
        if(Rows.SelectedItems.Count!=1||!FreeEditor())return;
        editing=(TermRow)Rows.SelectedItem;
        B("CancelEdit").Visibility=Visibility.Visible;
        B("Add").Content="应用修改";Label("EditorTitle").Text="编辑词条";
        Label("Instruction").Text="可以修改词条内容和提醒等级。";
        Input.Text=editing.Value;Grade.SelectedIndex=editing.Grade;Input.Focus();Input.SelectAll();
    }
    bool ApplyWords(){
        var snapshot=Active.ToLexicon();
        try{
            bool edit=editing!=null;
            int skips=Lexicon.Words(Input.Text).Length;
            var changes=Active.Change(Input.Text,Grade.SelectedIndex,editing);
            if(history.Count>=30)history.RemoveAt(0);
            history.Add(new KeyValuePair<int,Lexicon>(page,snapshot));
            int grade=Grade.SelectedIndex;
            ViewPage(page,"");SelectRow(changes[0]);if(!edit)Grade.SelectedIndex=grade;
            Notice((edit?"已修改词条":"已添加 "+changes.Count+" 条")+(changes.Count<skips?"，已跳过已有词条":"")+"。点“保存并返回”生效。");
            return true;
        }catch(Exception e){Notice(e.Message,true);return false;}
    }
    void RemoveWords(){
        var rows=Rows.SelectedItems.Cast<TermRow>().ToList();
        if(rows.Count==0||!FreeEditor())return;
        Remember();
        var selected=new HashSet<TermRow>(rows);
        Active.Rows.RemoveAll(x=>selected.Contains(x));
        ClearEdit();RefreshWords();Notice("已移除 "+rows.Count+" 条。可撤销，保存后生效。");
    }
    void UndoWords(){
        if(history.Count==0||!FreeEditor())return;
        var prev=history.Last();history.RemoveAt(history.Count-1);
        tables[prev.Key]=new WordTable(prev.Value);ViewPage(prev.Key,"");Notice("已撤销上一步。");
    }
    bool Confirm(string text){return MessageBox.Show(w,text,"禁用词汇表",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
    bool CanExit(){return history.Count==0&&!Draft()||Confirm("尚有未保存的词汇表更改。要放弃这些更改吗？");}
    void Back(){if(CanExit())HideWords();}
    void HideWords(){
        var host=C<ContentControl>("VocabularyHost");host.Visibility=Visibility.Collapsed;host.Content=null;
        foreach(UIElement x in C<Grid>("Root").Children)x.IsEnabled=true;
        editor=null;tables=null;history.Clear();editing=null;BumpFocus();
    }
    void BumpFocus(){Btn("Rules").Focus();}
    void SaveWords(){
        if(applying)return;
        if(Draft()&&!ApplyWords())return;
        if(history.Count==0){HideWords();return;}
        applying=true;
        try{
            var next=new Config{Settings=cfg.Settings,Claims=tables[0].ToLexicon(),Spec=tables[1].ToLexicon()};
            next.Save();cfg=next;
        }catch(Exception e){Notice("保存失败。"+e.Message,true);return;}
        finally{applying=false;}
        HideWords();
        if(docs.Count>0){int selected=Files.SelectedIndex;Load(docs);if(selected>=0&&selected<docs.Count)Files.SelectedIndex=selected;}
        Status(docs.Count==0?"词汇表已保存，可直接导入文件。":"词汇表已保存，原文件仍已载入。请重新检查。");
    }
}
}
