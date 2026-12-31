using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using System.Text.RegularExpressions;
namespace PatentCheck {
public partial class Source {
    public int Comments,Revisions;
    public bool IsWordFile,CoreAvailable;
    public readonly List<string> PropertyNames=new List<string>();
    static readonly HashSet<string> RevisionTags=new HashSet<string>{"ins","del","moveFrom","moveTo","pPrChange","rPrChange","sectPrChange","tblPrChange","tblGridChange","trPrChange","tcPrChange","numberingChange","cellIns","cellDel","cellMerge","tblPrExChange"};
    void ReadAudit(XElement root,Func<string,XElement> part,XNamespace w){
        IsWordFile=true;
        var anchors=new HashSet<string>();
        Action<XElement> inspect=x=>{
            if(x==null)return;
            foreach(var el in x.Descendants().Where(e=>e.Name.Namespace==w)){
                if(RevisionTags.Contains(el.Name.LocalName))Revisions++;
                if(el.Name.LocalName=="commentReference"||el.Name.LocalName=="commentRangeStart"){
                    anchors.Add((string)el.Attribute(w+"id")??"?");
                }
            }
        };
        inspect(root);
        var parts=new HashSet<string>{"word/footnotes.xml","word/endnotes.xml","word/styles.xml","word/numbering.xml"};
        string comments="word/comments.xml";
        var links=part("word/_rels/document.xml.rels");
        if(links!=null)foreach(var link in links.Elements()){
            string type=((string)link.Attribute("Type")??"").Split('/').Last();
            if(!Regex.IsMatch(type,"^(header|footer|comments|footnotes|endnotes)$")||string.Equals((string)link.Attribute("TargetMode"),"External",StringComparison.OrdinalIgnoreCase))continue;
            string target=(string)link.Attribute("Target");Uri u;
            if(target!=null&&Uri.TryCreate(new Uri("https://package.invalid/word/document.xml"),target,out u)&&u.Host=="package.invalid"){
                string key=Uri.UnescapeDataString(u.AbsolutePath.TrimStart('/'));
                if(type=="comments")comments=key;else parts.Add(key);
            }
        }
        foreach(var name in parts)inspect(part(name));
        var c=part(comments);
        Comments=Math.Max(anchors.Count,c==null?0:c.Descendants(w+"comment").Count());
        var core=part("docProps/core.xml");CoreAvailable=core!=null;
        if(core!=null)foreach(var el in core.Elements()){
            if(string.IsNullOrWhiteSpace(el.Value))continue;
            switch(el.Name.LocalName){
                case "creator":PropertyNames.Add("作者");break;
                case "lastModifiedBy":PropertyNames.Add("最后修改人");break;
                case "description":PropertyNames.Add("备注");break;
                case "keywords":PropertyNames.Add("关键词");break;
            }
        }
        var app=part("docProps/app.xml");
        if(app!=null&&app.Elements().Any(e=>e.Name.LocalName=="Company"&&!string.IsNullOrWhiteSpace(e.Value)))PropertyNames.Add("公司");
        var custom=part("docProps/custom.xml");
        if(custom!=null&&custom.Elements().Any(e=>!string.IsNullOrWhiteSpace(e.Value)))PropertyNames.Add("自定义属性");
    }
}
public partial class Review {
    void Audit(){
        if(!Doc.IsWordFile){
            if(options.Mode!=0){
                Notes.Insert(1,"文本未检查 Word 批注、修订及属性");
                Add(new Para{Index=0,Area="输入范围",Text="当前来源为纯文本，仅核查文字内容。"},2,"检查范围","","未检查 Word 批注、修订和文档属性","请导入保存后的 DOCX 以完成文件级核查。");
            }
            return;
        }
        var anchor=new Para{Area="Word 文件",Index=0,Text="文件级检查，请在 Word 的“审阅”或“文件 → 信息”中核实。"};
        if(options.Mode==0){
            if(Doc.Comments+Doc.Revisions>0)Notes.Insert(1,"保留批注 "+Doc.Comments+"、修订标记 "+Doc.Revisions);
            return;
        }
        int level=options.Mode==2?0:1;
        if(Doc.Comments>0)Add(anchor,level,"递交检查","","发现批注 "+Doc.Comments+" 条","检查文档批注，包括已解决但仍保留的批注。请在副本上核实。");
        if(Doc.Revisions>0)Add(anchor,level,"递交检查","","发现修订标记 "+Doc.Revisions+" 处","含插删、移动及格式等修订。按 XML 标记计数，可能与 Word 的合并显示不同。");
        if(Doc.PropertyNames.Count>0)Add(anchor,level,"递交检查","","文档属性有残留","发现已填写的"+string.Join("、",Doc.PropertyNames)+"。请核实是否需要清理。");
        if(Doc.WordName!=null){
            Notes.Insert(1,"活动快照可能缺少属性，请导入保存的 DOCX 复核");
            Add(anchor,2,"递交检查","","活动 Word 快照仅作预查","批注和属性可能不完整，请另存副本后导入 DOCX 复核。");
        }
    }
}
}
