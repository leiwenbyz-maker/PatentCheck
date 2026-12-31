using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace PatentCheck {
public partial class App {
    bool updating;
    ComboBox TypeBox{get{return C<ComboBox>("PatentType");}}
    ComboBox ModeBox{get{return C<ComboBox>("DraftMode");}}
    void BindPolicy(){
        TypeBox.ItemsSource=Policy.Types;ModeBox.ItemsSource=Policy.Modes;
        RefreshPolicy();
        TypeBox.SelectionChanged+=(s,e)=>PolicyChanged();
        ModeBox.SelectionChanged+=(s,e)=>PolicyChanged();
        Btn("Limits").Click+=(s,e)=>EditPolicy();
    }
    void RefreshPolicy(){
        updating=true;
        TypeBox.SelectedIndex=cfg.Settings.Type;ModeBox.SelectedIndex=cfg.Settings.Mode;
        updating=false;
    }
    void PolicyChanged(){
        if(updating||TypeBox.SelectedIndex<0||ModeBox.SelectedIndex<0)return;
        cfg.Settings.Type=TypeBox.SelectedIndex;cfg.Settings.Mode=ModeBox.SelectedIndex;
        ResetChecks();
    }
    void ResetChecks(){
        int n=Files.SelectedIndex;
        if(docs.Count>0){Load(docs);if(n>=0&&n<docs.Count)Files.SelectedIndex=n;}
        Status(Policy.Modes[cfg.Settings.Mode]+"   ·   "+Policy.Types[cfg.Settings.Type]+"   ·   "+(docs.Count==0?"请选择检查来源":"设置已改变，请重新检查。"));
    }
    static TextBlock Label14(string text,int size){
        return new TextBlock{Text=text,FontSize=size,Margin=new Thickness(0,5,0,5),TextWrapping=TextWrapping.Wrap,Foreground=new SolidColorBrush(Color.FromRgb(29,62,85))};
    }
    Grid BuildOptions(Window d){
        var o=cfg.Settings;
        var g=new Grid{Margin=new Thickness(24,15,24,18),Background=Brushes.White,Resources=w.Resources};
        TextElement.SetFontFamily(g,w.FontFamily);
        TextElement.SetFontSize(g,14);
        g.RowDefinitions.Add(new RowDefinition());
        g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var panel=new StackPanel();
        g.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        panel.Children.Add(Label14("权利要求篇幅提醒",18));
        panel.Children.Add(Label14("填写 0 关闭该项。权1单独设置时优先使用权1上限。字数含标点，不计编号及空白。",13));
        var fields=new TextBox[4];var defaults=new[]{o.NumberLimit,o.FirstLimit,o.EachLimit,o.TotalLimit};
        var labels=new[]{"权项数量上限","权1字数上限","单项字数上限","总字数上限"};
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,5,0,10)};
        panel.Children.Add(grid);
        for(int i=0;i<4;i++){
            var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,4)};
            var label=Label14(labels[i],14);label.Width=120;row.Children.Add(label);
            fields[i]=new TextBox{Text=defaults[i].ToString(),Width=104,Padding=new Thickness(7,5,7,5)};
            row.Children.Add(fields[i]);grid.Children.Add(row);
        }
        panel.Children.Add(Label14("可选检查",18));
        var boxes=new CheckBox[4];
        string[] titles={"个人习惯词条、权项多次使用“包括”","异常空格、中英文标点及标点组合","说明书内部章节缺失、名称、顺序及空章","序数缺项（如出现第二模块，未见第一模块）"};
        bool[] values={o.Style,o.Spacing,o.Chapters,o.Ordinal};
        for(int i=0;i<4;i++){
            boxes[i]=new CheckBox{Content=titles[i],IsChecked=values[i],Margin=new Thickness(0,6,0,6)};
            panel.Children.Add(boxes[i]);
        }
        panel.Children.Add(Label14("保存后默认使用　"+Policy.Types[o.Type]+"  /  "+Policy.Modes[o.Mode],15));
        panel.Children.Add(Label14("主界面切换选项立即生效。保存设置或词汇表后，下次启动沿用当前选项。内部稿允许保留批注和修订，客户稿提醒复核，递交稿重点提醒。",13));
        var bar=new DockPanel{Margin=new Thickness(0,10,0,0)};Grid.SetRow(bar,1);g.Children.Add(bar);
        var save=Action("保存设置",true);var cancel=Action("取消");
        DockPanel.SetDock(save,Dock.Right);DockPanel.SetDock(cancel,Dock.Right);
        bar.Children.Add(save);bar.Children.Add(cancel);
        var note=Label14("",12);note.Foreground=Brushes.Firebrick;bar.Children.Add(note);
        cancel.Click+=(s,e)=>d.Close();
        save.Click+=(s,e)=>{
            int[] v=new int[4];
            for(int i=0;i<4;i++){
                int top=i==0?500:1500000;
                if(!int.TryParse(fields[i].Text,out v[i])||v[i]<0||v[i]>top){
                    note.Text=labels[i]+"需填写 0 到 "+top+" 的整数。";fields[i].Focus();return;
                }
            }
            var next=new Policy{Type=o.Type,Mode=o.Mode,NumberLimit=v[0],FirstLimit=v[1],EachLimit=v[2],TotalLimit=v[3],
                Style=boxes[0].IsChecked==true,Spacing=boxes[1].IsChecked==true,Chapters=boxes[2].IsChecked==true,Ordinal=boxes[3].IsChecked==true};
            try{cfg.Settings=next;cfg.Save();}catch(Exception ex){cfg.Settings=o;note.Text=ex.Message;return;}
            d.Close();ResetChecks();
        };
        return g;
    }
    void EditPolicy(){
        var d=Dialog("检查设置   ·   PatentCheck 1.4",665,575);
        d.Content=BuildOptions(d);d.ShowDialog();
    }
}
}
