using System;
using System.Linq;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PatentCheck {
public partial class Source {
    // 1 权利要求，2 说明书，3 附图，4 摘要，0 未知
    public string HeaderInfo="";
    static int Kind(string text){
        string t=Clean(text??"");
        if(Regex.IsMatch(t,@"摘要附图|说明书附图|附图摘要"))return 3;
        if(Regex.IsMatch(t,@"说明书摘要|^摘要(?:第?\d|$)"))return 4;
        if(t.Contains("权利要求书")||t=="权利要求")return 1;
        if(t.Contains("说明书"))return 2;
        if(t=="附图")return 3;
        return 0;
    }
    static int Resolve(IEnumerable<int> types){
        var distinct=types.Where(t=>t>0).Distinct().ToList();
        return distinct.Count==0?0:distinct.Count==1?distinct.First():-1;
    }
    static bool Enabled(XElement element){
        return element!=null&&!element.Attributes().Any(a=>a.Name.LocalName=="val"&&Regex.IsMatch(a.Value,"^(false|0|off)$"));
    }
    static int ReadHeader(XElement hdr){
        if(hdr==null||hdr.Name.LocalName!="hdr")return 0;
        XNamespace w=hdr.Name.Namespace;
        return Kind(string.Concat(hdr.Descendants(w+"t").Where(t=>!t.Ancestors().Any(e=>
            e.Name==w+"moveFrom"||e.Name==w+"del"||e.Name.LocalName=="Fallback")).Select(t=>t.Value)));
    }
    void AssignHeaders(List<KeyValuePair<int,XElement>> ends,Func<string,XElement> part,XNamespace w){
        var rels=part("word/_rels/document.xml.rels");
        var settings=part("word/settings.xml");
        bool even=settings!=null&&Enabled(settings.Element(w+"evenAndOddHeaders"));
        var ids=new Dictionary<string,string>();
        if(rels!=null)foreach(var r in rels.Elements()){
            string id=(string)r.Attribute("Id"),target=(string)r.Attribute("Target");
            if(id==null||target==null||!((string)r.Attribute("Type")??"").EndsWith("/header")||
                String.Equals("External",(string)r.Attribute("TargetMode"),StringComparison.OrdinalIgnoreCase))continue;
            Uri u;
            if(Uri.TryCreate(new Uri("https://package.invalid/word/document.xml"),target,out u)&&u.Host=="package.invalid")
                ids[id]=Uri.UnescapeDataString(u.AbsolutePath.TrimStart('/'));
        }
        var cache=new Dictionary<string,int>();
        var inherited=new Dictionary<string,int>{{"default",0},{"even",0},{"first",0}};
        int start=0,sec=0;
        foreach(var pair in ends){
            sec++;
            var prop=pair.Value;
            if(prop!=null)foreach(var h in prop.Elements(w+"headerReference")){
                string type=(string)h.Attribute(w+"type")??"default";
                string id=h.Attributes().Where(a=>a.Name.LocalName=="id").Select(a=>a.Value).FirstOrDefault();
                if(id==null||!ids.ContainsKey(id)){inherited[type]=0;continue;}
                string key=ids[id];
                if(!cache.ContainsKey(key))cache[key]=ReadHeader(part(key));
                inherited[type]=cache[key];
            }
            bool first=prop!=null&&Enabled(prop.Element(w+"titlePg"));
            int kind=Resolve(new[]{inherited["default"],even?inherited["even"]:0,first?inherited["first"]:0});
            for(int i=start;i<pair.Key;i++){
                Lines[i].Section=sec;Lines[i].HeaderKind=kind;
            }
            start=pair.Key;
        }
        HeaderSummary();
    }
    internal void CheckWordHeaders(object document){
        // Range.WordOpenXML 有时不含页眉部件。仅使用当前活动文档，不读取旧磁盘副本。
        try{
            dynamic d=document;
            dynamic sections=d.Sections;
            int count=sections.Count;
            if(count<1||count>2000)return;
            var blocks=Lines.GroupBy(p=>p.Section).ToList();
            if(blocks.Count==count&&blocks.All(g=>g.First().HeaderKind>0))return;
            var types=new List<int>();
            var lengths=new List<int>();
            for(int i=1;i<=count;i++){
                dynamic section=sections[i];
                var kinds=new List<int>();
                foreach(int type in new[]{1,2,3}){
                    if(type==2&&Convert.ToInt32(section.PageSetup.DifferentFirstPageHeaderFooter)==0)continue;
                    if(type==3&&Convert.ToInt32(section.PageSetup.OddAndEvenPagesHeaderFooter)==0)continue;
                    dynamic header=section.Headers[type];
                    if(Convert.ToBoolean(header.Exists))kinds.Add(Kind((string)header.Range.Text));
                }
                types.Add(Resolve(kinds));
                if(blocks.Count!=count)lengths.Add((int)section.Range.Paragraphs.Count);
            }
            if(blocks.Count==count){
                for(int i=0;i<count;i++)if(types[i]!=0&&blocks[i].First().HeaderKind==0)
                    foreach(var p in blocks[i])p.HeaderKind=types[i];
            }else if(lengths.Sum()==Lines.Count){
                int at=0;
                for(int i=0;i<count;i++)for(int j=0;j<lengths[i];j++){
                    Lines[at].Section=i+1;Lines[at++].HeaderKind=types[i];
                }
            }else{HeaderInfo="Word 分节位置不匹配，请导入已保存的 DOCX";return;}
            HeaderSummary();
        }catch(Exception){HeaderSummary();}
    }
    void HeaderSummary(){
        var groups=Lines.GroupBy(p=>p.Section).Where(g=>g.Any(p=>!string.IsNullOrWhiteSpace(p.Text))).ToList();
        var labels=new[]{"正文推断","权要","说明书","附图","摘要"};
        HeaderInfo="页眉  "+string.Join(" / ",groups.Select(g=>{
            int code=g.First().HeaderKind;
            return "第"+g.Key+"节"+(code<0?"页眉冲突，按正文推断":labels[code]);
        }));
    }
    // 保留 Word 物理段号和段内偏移，使手动换行分隔的权项也能定位。
    public IEnumerable<Para> LogicalLines(){
        foreach(var p in Lines){
            int start=0;
            string[] fields=p.Text.Split('\v','\n','\r');
            foreach(var text in fields){
                yield return new Para{HasObject=p.HasObject,Index=p.Index,Section=p.Section,HeaderKind=p.HeaderKind,
                    Prefix=start==0?p.Prefix:"",Text=text,InParagraph=start};
                start+=text.Length+1;
            }
        }
    }
}
}
