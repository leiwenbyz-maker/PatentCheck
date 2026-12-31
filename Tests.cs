using System;
using System.IO;
using System.Text;
using System.Linq;
using System.IO.Compression;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace PatentCheck {
public partial class Tests{
    static int n=0,failed=0;
    static void Assert(bool pass,string name){n++;Console.WriteLine((pass?"PASS ":"FAIL ")+name);if(!pass)failed++;}
    static Review C(string txt){return Review.Run(Source.Paste(txt,0),true,new Config());}
    static Review S(string txt){return Review.Run(Source.Paste(txt,0),false,new Config());}
    static void Show(Review r){foreach(var f in r.Items)Console.WriteLine(f.Location+" "+f.Topic+" "+f.Summary+" "+f.Detail);}
    public static void Run(string dir){
        try{
            Console.OutputEncoding=Encoding.UTF8;
            var d=C(App.Demo);var spec=S(App.Demo);Show(d);Show(spec);
            Assert(d.Blocks.Count==4&&d.Items.All(f=>f.P.Claim>0),"claims separated");
            Assert(spec.Spec.Count==8&&spec.Items.All(f=>f.P.Claim==0),"description separated");
            Assert(d.Items.Count(f=>f.Topic=="引用基础")==1&&d.Items.Any(f=>f.Detail.Contains("权3 → 权1")),"one branch missing");
            Assert(d.Items.Any(f=>f.Summary.Contains("多项从权")),"multiple multiple");
            Assert(d.Items.Any(f=>f.Key=="该")&&d.Items.Any(f=>f.Key=="仅"),"strict user rules");
            Assert(spec.Items.Any(f=>f.Summary.Contains("第一部件对应标号")),"same name different id");
            Assert(spec.Items.Any(f=>f.Summary.Contains("标号 2 对应")),"same id different names");
            Assert(spec.Items.Any(f=>f.Key=="交底书")&&spec.Items.Any(f=>f.Key=="发明人"),"sensitive terms");
            Assert(spec.Items.Any(f=>f.Topic=="正文规范"),"claim number in spec");
            Assert(spec.Items.Any(f=>f.Topic=="步骤编号"),"missing step");
            var chain=C("1.一种方法，获取原始数据。\n2.根据权利要求1所述的方法，确定所述原始数据的目标特征。\n3.根据权利要求2所述的方法，基于所述原始数据和所述目标特征确定分类。");Show(chain);
            Assert(!chain.Items.Any(f=>f.Topic=="引用基础"),"inherited and direct");
            Assert(C("1.一种装置，包括第一部件。\n2.根据权利要求1所述的装置，所述第二部件与所述第一部件连接。").Items.Any(f=>f.Key=="所述第二部件"),"missing component");
            Assert(C("1.一种方法，获取数据，所述数据等于预设等级对应的约束值。").Items.Count==0,"false positives");
            Assert(C("1.一种方法，获取所述目标数据，生成目标数据。").Items.Any(f=>f.Topic=="引用基础"),"later text excluded");
            Assert(C("1.一种方法，获取数据。\n2.根据权利要求3所述的方法，使用所述数据。").Items.Any(f=>f.Summary.Contains("在后")),"forward reference");
            Assert(S("例如，可以将所述第一部件1连接至第一部件1。").Items.Count==0,"normal repeated id");
            Assert(S("一个是第一部件1，后面又叫第一部件2。").Items.Any(f=>f.Topic=="标号冲突"),"exact user example");
            Assert(S("该第一部件（1）通过第一部件（2）固定。").Items.Any(f=>f.Topic=="标号冲突"),"parenthesized marks");
            Assert(S("第一部件1和第二部件2，采样频率为100Hz，温度为30℃。").Items.Count==0,"distinct numbers with units");
            Assert(S("发明人确认。本发明涉及一种装置。权2实施例。").Items.Any(f=>f.Topic=="正文规范"),"layout phrases");
            Assert(S("例如，可以仅通过该模块实现。").Items.Count==0,"spec relaxed vocabulary");
            Assert(C("一种方法，其特征在于，获取所述第一结果。").Items.Any(f=>f.Topic=="引用基础"),"unnumbered claim");
            var xref=C("1.一种方法，获得输入信息。\n2.根据权利要求1所述的方法，获得输出数据。\n3.根据权利要求1至2中任意一项所述的方法，保存所述输出数据。");
            Assert(xref.Items.Count(f=>f.Topic=="引用基础")==1&&xref.Items.Any(f=>f.Detail.Contains("权3 → 权1")),"range paths");
            var pack=Source.Flat(@"<pkg:package xmlns:pkg='http://schemas.microsoft.com/office/2006/xmlPackage' xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'><pkg:part><pkg:xmlData><w:document><w:body><w:p><w:r><w:t>第一部件1，第一部件2</w:t></w:r></w:p></w:body></w:document></pkg:xmlData></pkg:part></pkg:package>");
            Assert(Review.Run(pack,false,new Config()).Items.Count==1,"Word flat OPC snapshot");
            Assert(S("1-底座；2-电机。\n所述底座2和电机1相连。").Items.Count(f=>f.Topic=="标号冲突")==4,"reverse list");
            Assert(S("联系 13800000000，abc@example.invalid。").Items.Count(f=>f.Topic=="敏感信息")==2,"pii pattern");
            var conf=new Config();conf.Spec.Strong="示范词";conf.Spec.Ignore="示范词库";
            Assert(Review.Run(Source.Paste("发明人，示范词库，示范词。",0),false,conf).Items.Count==1,"independent terms delete and exception");
            string loc=Path.Combine(dir,"sandbox-"+Guid.NewGuid().ToString("N"));
            Config.Folder=loc;
            conf.Save();var again=Config.Load();Assert(again.Spec.Strong=="示范词"&&again.Claims.Strong.Contains("该"),"settings roundtrip");
            var doc=Path.Combine(loc,"sample.docx");
            using(var z=new ZipArchive(File.Create(doc),ZipArchiveMode.Create)){
                using(var sw=new StreamWriter(z.CreateEntry("word/document.xml").Open()))sw.Write(@"<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'><w:body><w:p><w:del><w:r><w:delText>发明人</w:delText></w:r></w:del><w:ins><w:r><w:t>交底</w:t></w:r><w:r><w:t>书</w:t></w:r></w:ins></w:p></w:body></w:document>");
            }
            var data=Source.FileDoc(doc);
            Assert(data.Lines[0].Full=="交底书"&&data.Changes==2,"docx insert and delete");
            string number=@"<w:flat xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'><w:document><w:body><w:p><w:pPr><w:numPr><w:numId w:val='5'/></w:numPr></w:pPr><w:r><w:t>一种方法，获取信号。</w:t></w:r></w:p><w:p><w:pPr><w:numPr><w:numId w:val='5'/></w:numPr></w:pPr><w:r><w:t>根据权利要求1所述的方法，存储所述信号。</w:t></w:r></w:p></w:body></w:document><w:numbering><w:abstractNum w:abstractNumId='3'><w:lvl w:ilvl='0'><w:start w:val='1'/><w:numFmt w:val='decimal'/><w:lvlText w:val='%1.'/></w:lvl></w:abstractNum><w:num w:numId='5'><w:abstractNumId w:val='3'/></w:num></w:numbering></w:flat>";
            var numbered=Review.Run(Source.Flat(number),true,new Config());
            Assert(numbered.Blocks.Count==2&&numbered.Items.Count==0,"Word list numbering");
            Extra();SectionTests(loc);V14(loc);
            var app=new App(new string[0]);app.Inspect(Path.Combine(dir,"render.png"));
            Assert(File.Exists(Path.Combine(dir,"render.png")),"WPF render");
            if(Environment.GetEnvironmentVariable("PATENT_WORD_TEST")=="1")Word(loc);
            Console.WriteLine("Checks "+n+" Failed "+failed);
            Environment.ExitCode=failed;
        }catch(Exception ex){Console.WriteLine(ex.ToString());Environment.ExitCode=2;}
    }
    static List<Finding> Basis(string s){return C(s).Items.Where(t=>t.Topic=="引用基础").ToList();}
    static void Extra(){
        string one="1.一种方法，获取候选指令，";
        string mech="1.一种装置，包括壳体、转轴和固定座，";
        Assert(!Basis(one+"所述候选指令关联生成时的约束。").Any(),"association verb with prior term");
        var absent=Basis("1.一种方法，所述候选指令关联生成时的约束。");
        Assert(absent.Count==1&&absent[0].Key=="所述候选指令"&&absent[0].Severity==1,"association verb missing");
        Assert(!Basis("1.一种方法，建立关联关系，基于所述关联关系确定结果。").Any(),"association as noun");
        Assert(!Basis("1.一种方法，获取候选指令关联标识，所述候选指令关联标识用于查表。").Any(),"compound with association");
        var unclear=Basis(one+"所述候选指令关联标识用于查表。");
        Assert(unclear.Count==1&&unclear[0].Severity==3&&unclear[0].Key=="所述候选指令关联标识","longer association term pending");
        Assert(!Basis(one+"所述候选指令与模型标识相关联。").Any(),"related to");
        Assert(!Basis(one+"所述候选指令关联所述候选指令。").Any(),"nested terms");
        Assert(!Basis(one+"所述 候选 指令 关联生成时间。").Any(),"spaced verb");
        Assert(!Basis(mech+"所述转轴转动安装于所述固定座上，所述壳体内转动配合连接有所述转轴。").Any(),"mechanical collocations");
        Assert(!Basis(mech+"所述固定座上固定连接有所述壳体。").Any(),"fixed relation");
        Assert(!Basis(mech+"所述壳体的内壁上设置有所述固定座。").Any(),"possessive");
        Assert(!Basis("1.一种方法，获取中间向量，所述中间向量用于计算目标数据。").Any(),"vector protected");
        Assert(!Basis("1.一种方法，获取饱和度参数，根据所述饱和度参数确定颜色。").Any(),"compound and");
        Assert(!Basis("1.一种方法，获取目标数据集，所述目标数据集用于训练。").Any(),"dataset exact");
        Assert(Basis("1.一种方法，获取目标数据，基于所述目标数据集训练模型。").Any(t=>t.Severity==3&&t.Key=="所述目标数据集"&&t.Other!=null),"longer suffix uncertain");
        Assert(Basis("1.一种方法，获取目标数据集，使用所述目标数据。").Any(t=>t.Severity==3),"shorter noun pending");
        Assert(Basis("1.一种装置，包括第一支架和第二支架，所述支架与底座固定连接。").Any(t=>t.Severity==3),"number ambiguity");
        Assert(Basis("1.一种装置，包括第一支架，所述第二支架与底座固定连接。").Any(t=>t.Severity==1),"different number missing");
        Assert(Basis("1.一种方法，获取数据。\n2.根据权利要求1所述的方法，生成统计结果。\n3.根据权利要求1所述的方法，使用所述统计结果。").Any(t=>t.Detail.Contains("权3 → 权1")&&t.Other.Claim==2),"sibling separated");
        Assert(Basis("1.一种方法，记录所述检测标识。\n2.根据权利要求1所述的方法，保存所述检测标识。").Count==2,"unresolved reference is not introduction");
        Assert(!Basis("1.一种方法，获取数据。\n2.根据权利要求1所述的方法，得到目标结果，保存所述目标结果。").Any(),"same claim prior");
        Assert(Basis("1.一种方法，获取数据。\n2.根据权利要求1所述的方法，保存所述目标结果，得到目标结果。").Any(t=>t.Key=="所述目标结果"),"later cannot supply");
        var nested=Basis("1.一种方法，获取原始信号。\n2.根据权利要求1所述的方法，提取特征向量。\n3.根据权利要求1或2所述的方法，输出检测结果。\n4.根据权利要求3所述的方法，使用所述特征向量。");
        Assert(nested.Count==1&&nested[0].Detail.Contains("权4 → 权3 → 权1")&&nested[0].Detail.Contains("权4 → 权3 → 权2"),"nested paths");
        Assert(!Basis("1.一种设备，包括处理器，所述处理器被配置为执行指令。").Any(),"processor");
        Assert(C("1.一种装置，所诉侧璧设有私服电机。").Items.Count(t=>t.Topic=="词库"&&t.Severity==0)==3,"new typo terms");
        Assert(C("1.一种方法，将两数相等的对象等间距排布，读取等级等于1的约束值，进行等速移动。").Items.All(t=>t.Topic!="词库"),"negative contexts");
        Assert(C("1.一种计算机程序产品，程序执行近似算法，检测厚度、薄膜和强度。").Items.All(t=>t.Topic!="词库"),"safe technical terms");
        var custom=new Lexicon{Strong="自定义",Review="私服电机",Style="",Ignore="侧璧"};
        ClaimTerms.Upgrade(custom);ClaimTerms.Upgrade(custom);
        Assert(custom.Strong.Contains("自定义")&&!custom.Strong.Contains("私服电机")&&!custom.Strong.Contains("侧璧")&&custom.Strong.Split(new[]{"权力要求"},StringSplitOptions.None).Length==2,"safe claim dictionary upgrade");
        Assert(C("1.一种方法，读取目标信号目标信号。").Items.Any(t=>t.Topic=="文字"&&t.Severity==3),"repeated phrase");
        Assert(!Basis("1.一种装置，包括槽体和上盖，所述槽体上端设有凸缘，所述上盖卡设于所述凸缘外。").Any(),"orientation boundaries");
        Assert(!Basis("1.一种装置，包括第一安装座、第二安装座和传动轴，所述第一安装座固定在所述传动轴上，所述第二安装座滑动套设于所述传动轴的外周。").Any(),"sliding sleeve");
        Assert(!Basis("1.一种方法，获取多帧图像，将所述多帧图像输入预设模型，得到多个目标特征。").Any(),"input verb");
        Assert(!Basis("1.一种方法，获取输入信号，根据所述输入信号确定检测结果。\n2.根据权利要求1所述的方法，所述根据所述输入信号确定检测结果，包括建立映射表。").Any(),"nested step");
        Assert(!Basis("1.一种电子设备，包括处理器和存储器，所述存储器中存储有计算机程序，所述计算机程序被所述处理器执行时实现信号处理方法。").Any(),"execution");
        var cfgFile=Path.Combine(Config.Folder,"rules-v1.json");
        File.WriteAllText(cfgFile,@"{""Claims"":{""Strong"":""原词"",""Review"":""私服电机"",""Style"":"""",""Ignore"":""侧璧""},""Spec"":{""Strong"":""原文保留""}}");
        var upgraded=Config.Load();
        Assert(upgraded.Claims.Strong.Contains("原词")&&!upgraded.Claims.Strong.Contains("侧璧")&&upgraded.Spec.Strong=="原文保留","legacy config migration");
        upgraded.Claims.Strong=upgraded.Claims.Strong.Replace("连扳","");upgraded.Save();
        Assert(!Config.Load().Claims.Strong.Contains("连扳"),"delete after upgrade");
        Assert(!Lexicon.Words(Config.Load().Claims.Strong).Contains("该") && !Lexicon.Words(Config.Load().Claims.Review).Contains("约"),"old deletions remain deleted");
        Assert(Lexicon.Words(upgraded.Claims.Review).Contains("私服电机") && !Lexicon.Words(upgraded.Claims.Strong).Contains("私服电机"),"custom grade kept");
        Assert(Lexicon.Default(true).List().SelectMany(x=>Lexicon.Words(x)).Distinct().Count()==231 && Lexicon.Default(false).List().SelectMany(x=>Lexicon.Words(x)).Distinct().Count()==204,"merged vocabulary totals");
        Assert(S("例如，可选地采用私服电机。").Items.All(t=>t.Key!="私服电机"),"spec stays separate");
    }

    static void SectionTests(string loc){
        var template=Environment.GetEnvironmentVariable("PATENT_TEMPLATE_TEST");
        if(!string.IsNullOrEmpty(template)){
            var s=Source.FileDoc(template);
            Console.WriteLine(s.HeaderInfo);
            var a=Review.Run(s,false,new Config());var b=Review.Run(s,true,new Config());
            Console.WriteLine("Spec "+a.Spec.Count+" claims "+b.Blocks.Count+" "+a.AbstractStatus);
            Assert(b.Blocks.Count==10&&b.Blocks.SelectMany(t=>t.Lines).All(p=>p.Section==2),"template all claims");
            Assert(a.Spec.Count>0&&a.Spec.All(p=>p.Section==1)&&a.Abstract.Count>0&&a.Abstract.All(p=>p.Section==3),"template boundaries");
        }
        Assert(S("说明书摘要\n"+new string('字',299)+"。").Items.Count==0,"300 allowed");
        var over=S("摘要\n"+new string('字',298)+"， \tA\n。");
        Assert(over.AbstractLength==301&&over.Items.Single().Key=="。"&&over.Items.Single().P.Index==3,"301 actual position and punctuation");
        Assert(Review.Run(Source.Paste("标题A-123。",4),false,new Config()).AbstractLength==8,"abstract paste");
        Assert(S("说明书摘要\n甲乙\n摘要附图\n忽略\n说明书\n第一部件1").AbstractLength==2,"drawing excluded");
        string ns=" xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main' xmlns:r='http://schemas.openxmlformats.org/officeDocument/2006/relationships'";
        var titles=new[]{"权 利 要 求 书","说 明 书","说明书附图","说 明 书 摘 要"};
        var content=new[]{
            "<w:p><w:r><w:t>1.一种封装方法，其特征在于，获取基板。</w:t><w:br/><w:t>2.根据权利要求 1 所述的方法，其特征在于，处理该基板。</w:t></w:r></w:p>",
            "<w:p><w:r><w:t>具体实施方式</w:t></w:r></w:p><w:p><w:r><w:t>仅在说明书检查发明人。</w:t></w:r></w:p>",
            "<w:p><w:r><w:t>交底书。根据权利要求2所述。</w:t></w:r></w:p>",
            "<w:p><w:r><w:t>说明书摘要</w:t></w:r></w:p><w:p><w:r><w:t>"+new string('汉',299)+"。</w:t></w:r></w:p><w:p><w:del><w:r><w:delText>删除</w:delText></w:r></w:del><w:ins><w:r><w:t>！</w:t></w:r></w:ins></w:p>"};
        var parts=new Dictionary<string,string>();
        string rels="<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'>";
        for(int i=0;i<4;i++){
            string file="header"+(15-i)+".xml";
            rels+="<Relationship Id='h"+i+"' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/header' Target='"+(i==1?"/word/":"")+file+"'/>";
            parts["word/"+file]="<w:hdr"+ns+"><w:p><w:r><w:t>"+titles[i].Substring(0,1)+"</w:t></w:r><w:r><w:t>"+titles[i].Substring(1)+"</w:t></w:r></w:p></w:hdr>";
        }
        parts["word/_rels/document.xml.rels"]=rels+"</Relationships>";
        var permutations=from a in Enumerable.Range(0,4) from b in Enumerable.Range(0,4) from c in Enumerable.Range(0,4) from d in Enumerable.Range(0,4) let v=new[]{a,b,c,d} where v.Distinct().Count()==4 select v;
        foreach(var order in permutations){
            string body="";
            foreach(int i in order){
                string sect="<w:sectPr><w:headerReference w:type='default' r:id='h"+i+"'/></w:sectPr>";
                body+=content[i]+(order.Last()==i?sect:"<w:p><w:pPr>"+sect+"</w:pPr></w:p>");
            }
            parts["word/document.xml"]="<w:document"+ns+"><w:body>"+body+"</w:body></w:document>";
            string file=Path.Combine(loc,"sections.docx");
            using(var zip=new ZipArchive(File.Create(file),ZipArchiveMode.Create))
                foreach(var kv in parts)using(var sw=new StreamWriter(zip.CreateEntry(kv.Key).Open()))sw.Write(kv.Value);
            var source=Source.FileDoc(file);
            Assert(GoodSections(source),"section order "+string.Join("-",order));
        }
        string xml="<pkg:package xmlns:pkg='http://schemas.microsoft.com/office/2006/xmlPackage'>"+string.Concat(parts.Select(kv=>"<pkg:part pkg:name='/"+kv.Key+"'><pkg:xmlData>"+kv.Value+"</pkg:xmlData></pkg:part>"))+"</pkg:package>";
        Assert(GoodSections(Source.Flat(xml)),"flat package headers");
        string first=xml.Replace("<w:headerReference w:type='default' r:id='h0'/>","<w:headerReference w:type='first' r:id='h0'/><w:titlePg/><w:headerReference w:type='default' r:id='empty'/>");
        Assert(GoodSections(Source.Flat(first)),"first-page header");
        string inherited=xml.Replace(new string('汉',299)+"。</w:t></w:r></w:p>",new string('汉',299)+"。</w:t></w:r></w:p><w:p><w:pPr><w:sectPr><w:headerReference w:type='default' r:id='h3'/></w:sectPr></w:pPr></w:p>").Replace("<w:p><w:pPr><w:sectPr><w:headerReference w:type='default' r:id='h3'/></w:sectPr></w:pPr></w:p>"+content[2],"<w:p><w:pPr><w:sectPr/></w:pPr></w:p>"+content[2]);
        Assert(GoodSections(Source.Flat(inherited)),"linked previous header");
    }
    static bool GoodSections(Source s){
        var a=Review.Run(s,false,new Config());var b=Review.Run(s,true,new Config());
        return a.Spec.Count==1&&a.Items.Count(i=>i.Topic!="章节")==2&&a.Items.Count(i=>i.Topic=="章节"&&i.Summary.StartsWith("未识别章节"))==4&&a.Items.Any(v=>v.Key=="发明人")&&a.AbstractLength==301&&a.Items.Any(v=>v.Key=="！")&&
            b.Blocks.Count==2&&b.Blocks[1].Lines[0].InParagraph>0&&b.Items.Any(v=>v.Key=="该")&&b.Items.All(v=>v.P.HeaderKind==1);
    }
    static void Word(string loc){
        dynamic a=null,d=null;
        try{
            a=Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application"));
            a.Visible=false;a.DisplayAlerts=0;
            d=a.Documents.Add();d.Content.Text=App.Demo.Replace("\n","\r");
            d.SaveAs2(Path.Combine(loc,"word.docx"),12);
            var disk=Source.FileDoc(Path.Combine(loc,"word.docx"));Assert(SpecOk(disk),"real Word DOCX");
            d.TrackRevisions=true;
            dynamic tail=d.Range(d.Content.End-1,d.Content.End-1);tail.InsertBefore("测试待补充");
            Source snap=Source.FromWord((object)d);Assert(snap.Lines.Last().Text.Contains("测试待补充")&&snap.Changes>0,"unsaved revision");
            var hit=Review.Run(snap,false,new Config()).Items.First(f=>f.Key=="交底书");
            Source.Select((object)d,hit.P,hit.Key,hit.Offset);Assert((string)a.Selection.Text=="交底书","live locate");
            Assert(!disk.Lines.Last().Text.Contains("测试待补充"),"disk unchanged");
        }catch(Exception e){Console.WriteLine(e.ToString());failed++;}
        finally{if(d!=null)d.Close(false);if(a!=null)a.Quit(false);}
    }
    static bool SpecOk(Source s){return Review.Run(s,false,new Config()).Items.Any(i=>i.Key=="交底书");}
}
}
