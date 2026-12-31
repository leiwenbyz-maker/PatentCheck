using System;
using System.IO;
using System.Text;
using System.Linq;
using System.IO.Compression;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace PatentCheck {
public class Tests{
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
            SectionTests(loc);
            var app=new App(new string[0]);app.Inspect(Path.Combine(dir,"render.png"));
            Assert(File.Exists(Path.Combine(dir,"render.png")),"WPF render");
            if(Environment.GetEnvironmentVariable("PATENT_WORD_TEST")=="1")Word(loc);
            Console.WriteLine("Checks "+n+" Failed "+failed);
            Environment.ExitCode=failed;
        }catch(Exception ex){Console.WriteLine(ex.ToString());Environment.ExitCode=2;}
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
        return a.Spec.Count==1&&a.Items.Count==2&&a.Items.Any(v=>v.Key=="发明人")&&a.AbstractLength==301&&a.Items.Any(v=>v.Key=="！")&&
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
