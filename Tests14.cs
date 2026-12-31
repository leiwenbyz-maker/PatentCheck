using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows;
namespace PatentCheck {
public partial class Tests {
    static void V14(string root){
        Func<Review,string,bool> has=(r,k)=>r.Items.Any(f=>f.Summary.Contains(k));
        Func<Review,string,bool> topic=(r,k)=>r.Items.Any(f=>f.Topic==k);
        string prior="1.一种装置。\n2.一种装置。\n3.根据权利要求";
        Assert(has(C(prior+"1、2、2中任一项所述的装置。"),"重复引用权2"),"A01 duplicate");
        Assert(has(C(prior+"1至2或2所述的装置。"),"重复引用权2"),"A01 overlap");
        Assert(has(C(prior+"1、2中任一项任一项所述的装置。"),"引用句式"),"A02 format");
        Assert(has(C(prior+"1至所述的装置。"),"引用句式"),"A02 incomplete");
        Assert(has(C("1.一种装置，所述该模块为电机。"),"指代重复"),"A03 pronouns");
        Assert(topic(C("1.一种装置，设置第二模块。"),"序数"),"A04 ordinal");
        Assert(!topic(C("1.一种装置，设置第二模块和第一模块。"),"序数"),"A04 order independent");
        Assert(has(C("1.一种方法，步骤一。步骤二。"),"多个中文句号"),"A05 count");
        Assert(has(C("1.一种方法，步骤一；"),"末尾标点"),"A06 tail");
        Assert(!topic(C("1。一种方法，\n设置电压为1.5伏；\n记录数据。"),"权项标点"),"A05 numbering and decimals");
        Assert(topic(C("1.一种方法，包括（处理。"),"符号配对")&&topic(S("测试【装置）。”"),"符号配对"),"A07 pairs");
        Assert(!topic(C("1）一种方法，记录（数值\n及范围），区间为[0,1)。"),"符号配对"),"A07 numbered and half-open ranges");
        Assert(topic(S("本申请,涉及设备。"),"标点"),"A08 punctuation");
        var settings=new Config{Settings=new Policy{Type=2,NumberLimit=1,FirstLimit=2,EachLimit=2,TotalLimit=4,Style=false,Spacing=false,Ordinal=false}};
        var lengths=Review.Run(Source.Paste("1.一种方法。\n2.一种组件。",1),true,settings);
        Assert(has(lengths,"超过设定的 1 项"),"A09 count");
        Assert(lengths.Items.Count(f=>f.Topic=="篇幅")==4&&lengths.ClaimLength==10,"A10 length thresholds");
        Assert(!topic(Review.Run(Source.Paste("1.一种装置，第二模块  连接上述设备。",1),true,settings),"序数"),"ordinal toggle");
        Assert(!topic(Review.Run(Source.Paste("1.一种装置，第二模块  连接上述设备。",1),true,settings),"空格"),"spacing toggle");
        Assert(!topic(Review.Run(Source.Paste("1.一种装置，第二模块  连接上述设备。",1),true,settings),"词库"),"habit toggle");
        Assert(topic(lengths,"申请类型"),"utility method");
        Assert(has(S("说明书\n技术领域\n本申请涉及机械。\n发明内容\n本发明提供一种产品。"),"未识别章节 · 背景技术"),"A11 missing");
        Assert(has(S("技术领城\n本申请涉及机械。"),"疑似错写"),"A12 typo");
        var chapters=S("说明书\n背景技术\n背景技术\n正文。\n技术领域\n内容。");
        Assert(has(chapters,"重复")&&has(chapters,"顺序异常")&&has(chapters,"章节内容为空"),"A13 duplicated empty order");
        Assert(!topic(S("具体实施方式\n本申请涉及机械。"),"章节"),"partial paste");
        var typed=S("发明内容\n本实用新型涉及设备。");
        Assert(typed.Profile.Contains("发明")&&topic(typed,"申请类型"),"A14 auto type");
        Assert(topic(Review.Run(Source.Paste("发明内容\n本申请涉及设备。",2),false,settings),"申请类型"),"A14 manual override");
        Assert(has(S("具有支架，其特征在于，包括基板。"),"权利要求句式"),"A15 claims in body");
        Assert(has(S("开始运行。开始运行。"),"相邻语句")&&has(S("[0001]正文示例。\n[0002]正文示例。"),"段落内容重复"),"A16 duplicates");
        var figures=S("附图说明\n图1为正视图。\n图1为侧视图。\n图2是背面。\n图4为剖面图。\n具体实施方式\n如图1所示，参阅图4。");
        Assert(has(figures,"图1 重复定义")&&has(figures,"未找到图3"),"A17 duplicate and gap");
        Assert(has(figures,"未见图2")&&!has(figures,"未见图1"),"A18 missing in implementation");
        Assert(!topic(S("附图说明\n图1（a）是正视图。\n图1（b）是背面图。\n具体实施方式\n见图1。"),"编号引用"),"subfigures");
        Assert(!has(S("附图说明\n图1至图3是示意图。\n具体实施方式\n如图1至图3所示。"),"未见图"),"figure ranges");
        var ids=S("具体实施方式\n实施例1\n说明。\n实施例3\n对比例一\n对比例三\n参见实施例5。\n表1 数据\n表3 数据\n参见表4。");
        Assert(has(ids,"未找到实施例2")&&has(ids,"未找到对比例2")&&has(ids,"未找到实施例5"),"A19 examples");
        Assert(has(ids,"未找到表2")&&has(ids,"未找到表4"),"A20 table numbers");
        Assert(has(S("说明书摘要\n本申请参考权利要求1，待补充。"),"待补充"),"A21 abstract terms");
        Assert(!topic(S("说明书摘要\n本申请介绍一种装置。\n摘要附图\n发明人"),"词库"),"abstract figure excluded");
        Assert(has(S("说明书摘要\n摘要附图\n图1"),"摘要正文为空"),"A22 empty");
        Assert(has(S("说明书摘要\n一种夹具\n本申请公开一种夹具。"),"重复列出名称"),"A22 title");
        Assert(S("说明书摘要：示例。").AbstractLength==3,"inline abstract");
        string ns=" xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'";
        var path=Path.Combine(root,"audit.docx");
        var parts=new Dictionary<string,string>{
            {"word/document.xml","<w:document"+ns+"><w:body><w:p><w:pPr><w:pPrChange/></w:pPr><w:r><w:t>说明书正文。</w:t></w:r><w:ins><w:r><w:t>现有内容。</w:t></w:r></w:ins></w:p></w:body></w:document>"},
            {"word/comments.xml","<w:comments"+ns+"><w:comment w:id='3'/><w:comment w:id='4'/></w:comments>"},
            {"docProps/core.xml","<props><creator>Tester</creator><lastModifiedBy>Reviewer</lastModifiedBy><description>Memo</description></props>"}
        };
        using(var z=new ZipArchive(File.Create(path),ZipArchiveMode.Create))foreach(var kv in parts)
            using(var sw=new StreamWriter(z.CreateEntry(kv.Key).Open()))sw.Write(kv.Value);
        byte[] original=File.ReadAllBytes(path);var source=Source.FileDoc(path);
        var final=Review.Run(source,false,new Config{Settings=new Policy{Mode=2}});
        var customer=Review.Run(source,false,new Config{Settings=new Policy{Mode=1}});
        Assert(has(final,"批注 2 条"),"A23 comments");
        Assert(has(final,"修订标记 2 处"),"A24 content and formatting");
        Assert(final.Items.Any(f=>f.Detail.Contains("作者、最后修改人、备注")&&!f.Detail.Contains("Tester")),"A25 metadata");
        Assert(final.Items.Count(f=>f.Topic=="递交检查"&&f.Severity==0)==3&&customer.Items.Count(f=>f.Topic=="递交检查"&&f.Severity==1)==3,"review modes");
        Assert(!topic(Review.Run(source,false,new Config()),"递交检查"),"internal mode");
        Assert(original.SequenceEqual(File.ReadAllBytes(path)),"source file unchanged");
        Assert(topic(S("错误！未找到引用源。"),"域错误")&&topic(S("Error! Bookmark not defined."),"域错误"),"A26 broken fields");
        Assert(topic(S("输出\u200b信号。"),"特殊字符")&&topic(S("包含  多余空格。"),"空格"),"A27 spacing and invisible");
        Assert(!has(S("附图说明\n图1为侧视图。\n图2为正视图。\n图3为俯视图。\n具体实施方式\n如图1、2和3所示。"),"未见图"),"compact figure references");
        Assert(!has(S("说明书摘要\n本申请公开一种方法。"),"摘要正文为空"),"nonempty abstract");
        Assert(!has(S("正文请参考列表一，图像代表一种结构。"),"未找到表"),"avoid spurious tables");
        Assert(!has(S("图1是示意图。\n具体实施方式\n图1是示意图。"),"重复定义"),"caption vs citation");
        Assert(topic(Review.Run(Source.Paste("1.一种方法。",1),true,new Config{Settings=new Policy{Mode=2}}),"检查范围"),"plain text limitation visible");
        Assert(!topic(Review.Run(Source.Paste("1.一种方法。",1),true,new Config{Settings=new Policy{FirstLimit=5}}),"篇幅"),"word threshold inclusive");
        Assert(!topic(Review.Run(Source.Paste("说明书\n技术领域\n描述。\n具体实施方式\n具体描述。",2),false,new Config{Settings=new Policy{Chapters=false}}),"章节"),"disable structure checks");
        File.WriteAllText(Path.Combine(Config.Folder,"rules-v1.json"),@"{""WordRevision"":1,""Claims"":{""Strong"":""自设词"",""Review"":"""",""Style"":"""",""Ignore"":""例外""},""Spec"":{""Strong"":""专用词""}}");
        var old=Config.Load();
        Assert(old.Settings.FirstLimit==450&&old.Claims.Strong=="自设词"&&old.Claims.Ignore=="例外"&&old.Spec.Strong=="专用词","v1.3 settings import");
        settings.Save();var read=Config.Load().Settings;
        Assert(read.Type==2&&read.FirstLimit==2&&!read.Style&&!read.Spacing,"settings roundtrip 1.4");
    }
}
}
