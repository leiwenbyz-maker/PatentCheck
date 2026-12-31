using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Text;
using System.Collections.Generic;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PatentCheck {
public class Para {
    public bool HasObject;
    public string Text, Area="说明书", Prefix="", Num="";
    public int Index, Claim, Section, HeaderKind, InParagraph;
    public string Place {get{return (Claim>0?"权"+Claim:Area)+(Num==""?" · 段"+Index:" "+Num);}}
    public string Full {get{return Prefix+Text;}}
}
public partial class Source {
    public string Name, Path, WordName;
    public List<Para> Lines=new List<Para>();
    public int Mode; // 0 自动，1 权要，2 说明书
    public int Changes;
    public bool UncertainLists;
    public override string ToString(){return Name;}
    public static Source Paste(string text,int mode){
        var s=new Source{Name="粘贴文本",Mode=mode};
        foreach(string v in Regex.Split(text,@"\r\n|[\n\r\v]"))s.Add(v,"");
        s.Validate(); return s;
    }
    void Add(string v,string pre){
        Lines.Add(new Para{Text=v,Index=Lines.Count+1,Prefix=pre});
    }
    void Validate(){
        if(!Lines.Any(p=>p.HeaderKind==4||!String.IsNullOrWhiteSpace(p.Text)))throw new Exception("没有可读取的正文，请检查文档是否为扫描件或空文档。");
        if(Lines.Count>30000||Lines.Sum(p=>p.Text.Length)>1500000||Lines.Any(p=>p.Text.Length>120000))throw new Exception("文档过长，请分段粘贴检查。");
    }
    static XDocument LoadXml(Stream stream){
        using(var reader=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=120000000}))
            return XDocument.Load(reader);
    }
    static XElement Get(ZipArchive zip,string part){
        var file=zip.GetEntry(part);
        if(file==null)return null;
        using(var stream=file.Open())return LoadXml(stream).Root;
    }
    public static Source FileDoc(string path){
        string ext=System.IO.Path.GetExtension(path).ToLowerInvariant();
        Source s;
        if(ext==".txt")s=Paste(File.ReadAllText(path,Encoding.UTF8),0);
        else if(ext==".docx"){
            using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var z=new ZipArchive(f,ZipArchiveMode.Read)){
                s=Read(key=>Get(z,key));
            }
        }else throw new Exception("仅接受 .docx 或 UTF-8 文本。旧版 .doc 请在 Word 中打开后读取。");
        s.Path=path;s.Name=System.IO.Path.GetFileName(path);return s;
    }
    public static Source Flat(string raw){
        using(var ms=new MemoryStream(Encoding.UTF8.GetBytes(raw))){
            var x=LoadXml(ms);
            XNamespace pkg="http://schemas.microsoft.com/office/2006/xmlPackage";
            var parts=new Dictionary<string,XElement>();
            foreach(var p in x.Descendants(pkg+"part")){
                string key=((string)p.Attribute(pkg+"name")??"").TrimStart('/');
                var item=p.Elements(pkg+"xmlData").Elements().FirstOrDefault();
                if(key!=""&&item!=null)parts[key]=item;
            }
            if(!parts.ContainsKey("word/document.xml")){
                foreach(var part in new[]{"document","numbering","styles"})
                    parts["word/"+part+".xml"]=x.Descendants().FirstOrDefault(e=>e.Name.LocalName==part);
            }
            return Read(key=>parts.ContainsKey(key)?parts[key]:null);
        }
    }
    static Source Read(Func<string,XElement> part){
        var root=part("word/document.xml");
        var numbering=part("word/numbering.xml");
        var styles=part("word/styles.xml");
        if(root==null)throw new Exception("未找到 Word 正文。");
        XNamespace w=root.Name.Namespace;
        var s=new Source();
        var counts=new Dictionary<string,int>();
        Func<XElement,string,string> val=(e,name)=>e==null?null:(string)e.Elements(w+name).Attributes(w+"val").FirstOrDefault();
        s.Changes=root.Descendants().Count(e=>e.Name==w+"del"||e.Name==w+"ins"||e.Name==w+"moveFrom"||e.Name==w+"moveTo");
        var body=root.Element(w+"body");
        if(body==null)throw new Exception("正文结构无法识别。");
        var ends=new List<KeyValuePair<int,XElement>>();
        foreach(var p in body.Descendants(w+"p")){
            if(p.Ancestors().Any(a=>a.Name==w+"p"||a.Name.LocalName=="Fallback"||a.Name==w+"del"||a.Name==w+"moveFrom"))continue;
            var b=new StringBuilder();
            foreach(var e in p.Descendants().Where(e=>e.Name==w+"t"||e.Name==w+"tab"||e.Name==w+"br"||e.Name==w+"cr"||(e.Name.LocalName=="t"&&e.Name.NamespaceName.Contains("math")))){
                if(e.Ancestors().TakeWhile(a=>a!=p).Any(a=>a.Name==w+"del"||a.Name==w+"moveFrom"||a.Name==w+"p"||a.Name==w+"pPr"||a.Name.LocalName=="Fallback"))continue;
                b.Append(e.Name.LocalName=="t"?e.Value:e.Name==w+"tab"?"\t":"\v");
            }
            var pp=p.Element(w+"pPr");
            var np=pp==null?null:pp.Element(w+"numPr");
            string style=val(pp,"pStyle");
            if(np==null && style!=null && styles!=null)np=styles.Elements(w+"style").Where(e=>(string)e.Attribute(w+"styleId")==style).Elements(w+"pPr").Elements(w+"numPr").FirstOrDefault();
            string id=val(np,"numId"),level=val(np,"ilvl")??"0",pre="";
            if(id!=null&&id!="0"&&numbering!=null){
                var num=numbering.Elements(w+"num").FirstOrDefault(e=>(string)e.Attribute(w+"numId")==id);
                string aid=val(num,"abstractNumId");
                var lvl=numbering.Elements(w+"abstractNum").Where(e=>(string)e.Attribute(w+"abstractNumId")==aid).Elements(w+"lvl").FirstOrDefault(e=>(string)e.Attribute(w+"ilvl")==level);
                var over=num==null?null:num.Elements(w+"lvlOverride").FirstOrDefault(e=>(string)e.Attribute(w+"ilvl")==level);
                if(level=="0"&&(val(lvl,"numFmt")??"").StartsWith("decimal")){
                    int start;
                    if(!counts.ContainsKey(id))counts[id]=int.TryParse(val(over,"startOverride")??val(lvl,"start"),out start)?start:1;
                    pre=(val(lvl,"lvlText")??"%1.").Replace("%1",(counts[id]++).ToString())+" ";
                }else if(val(lvl,"numFmt")!="bullet")s.UncertainLists=true;
            }
            s.Add(b.ToString(),pre);
            s.Lines.Last().HasObject=p.Descendants().Any(e=>e.Name.LocalName=="drawing"||e.Name.LocalName=="object"||e.Name.LocalName=="pict"||e.Name.LocalName=="oMath");
            var section=pp==null?null:pp.Element(w+"sectPr");
            if(section!=null&&!p.Ancestors(w+"tbl").Any())
                ends.Add(new KeyValuePair<int,XElement>(s.Lines.Count,section));
        }
        ends.Add(new KeyValuePair<int,XElement>(s.Lines.Count,body.Element(w+"sectPr")));
        s.AssignHeaders(ends,part,w);
        s.ReadAudit(root,part,w);
        s.Validate();return s;
    }
    public static Source FromWord(object doc){
        dynamic d=doc;
        string name=d.Name, full=d.FullName;
        string xml=d.Content.WordOpenXML;
        Source s=Flat(xml);s.Name="Word · "+name;s.WordName=full;
        s.CheckWordHeaders(doc);return s;
    }
    public static Source Current(){
        dynamic app=Marshal.GetActiveObject("Word.Application");
        return FromWord((object)app.ActiveDocument);
    }
    public static string Clean(string t){return Regex.Replace(t,@"[\s\u0001\u0007\u200b\u3000]","");}
    public static void Jump(Source s,Para p,string token,int offset){
        dynamic app=Marshal.GetActiveObject("Word.Application");
        dynamic doc=app.ActiveDocument;
        if(!String.Equals((string)doc.FullName,s.WordName??s.Path,StringComparison.OrdinalIgnoreCase))
            throw new Exception("请先在 Word 中切换到本次检查的原文，再定位。");
        Select((object)doc,p,token,offset);
        app.Activate();
    }
    public static void Select(object document,Para p,string token,int offset){
        dynamic doc=document;
        dynamic range=doc.Paragraphs[p.Index].Range;
        string live=((string)range.Text).TrimEnd('\r','\a');
        if(p.InParagraph+p.Text.Length>live.Length||Clean(live.Substring(p.InParagraph,p.Text.Length))!=Clean(p.Text))throw new Exception("原文已变化或段落包含复杂修订，请重新读取。可在下方核对快照。");
        int k=p.InParagraph+Math.Max(0,offset-p.Prefix.Length);
        if(token.Length>0&&k+token.Length<=live.Length&&live.Substring(k,token.Length)==token){
            int start=range.Start;
            dynamic sub=doc.Range(start+k,start+k+token.Length);
            if((string)sub.Text==token){sub.Select();return;}
        }
        range.Select();
    }
}
}
