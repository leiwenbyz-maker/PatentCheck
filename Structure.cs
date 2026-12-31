using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace PatentCheck {
public partial class Review {
    class Heading {public Para P;public int Rank;public string Name;public bool Content;}
    readonly List<Heading> heads=new List<Heading>();
    bool fullSpec,hasFigTitles;
    Para absStart;
    static readonly string[] ChaptersList={"技术领域","背景技术","发明内容","附图说明","具体实施方式"};
    void RememberTitle(Para p,string name){
        p.Area="说明书";
        if(name=="说明书"){fullSpec=true;return;}
        int i=Array.IndexOf(ChaptersList,name);
        if(name=="实用新型内容"||name=="发明的内容")i=2;
        if(name=="具体实施例")i=4;
        if(i>=0)heads.Add(new Heading{P=p,Name=name,Rank=i});
    }
    static string BodyText(Para p){
        return Regex.Replace(p.Full,@"^\s*(?:[\[【［]\d{3,6}[\]】］]\s*)?","").Trim();
    }
    static bool NearTitle(string a,string b){
        if(Math.Abs(a.Length-b.Length)>1)return false;
        if(a.Length==b.Length)return a.Where((c,i)=>c!=b[i]).Count()==1;
        if(a.Length<b.Length)return NearTitle(b,a);
        for(int i=0;i<a.Length;i++)if(a.Remove(i,1)==b)return true;
        return false;
    }
    void Chapters(){
        bool complete=fullSpec||heads.Select(h=>h.Rank).Distinct().Count()>=2;
        string[] names=(string[])ChaptersList.Clone();
        if(actual==2)names[2]="实用新型内容";
        var seen=new Dictionary<int,Para>();int last=-1;
        foreach(var h in heads){
            if(h.Rank==2&&actual!=0&&(h.Name=="实用新型内容")!=(actual==2))
                Add(h.P,0,"申请类型",h.Name,"章节标题与申请类型不符","请核对是否应写作“"+names[2]+"”。");
            if(!options.Chapters)continue;
            if(seen.ContainsKey(h.Rank))Add(h.P,1,"章节",h.Name,"章节重复 · "+h.Name,"请核对两处标题。",-1,seen[h.Rank]);
            else if(h.Rank<last)Add(h.P,1,"章节",h.Name,"说明书内部章节顺序异常","仅按说明书内部标题核对，不限制其他文件的排列。");
            if(!h.Content)Add(h.P,0,"章节",h.Name,"章节内容为空 · "+h.Name,"未发现可读取的正文或嵌入对象，请核对原文。");
            last=h.Rank;seen[h.Rank]=h.P;
        }
        var paragraphs=new Dictionary<string,Para>();string previous="";Para prior=null;
        foreach(var p in Spec){
            string raw=BodyText(p),key=Source.Clean(raw);
            string title=key.Trim('【','】','：',':');
            if(options.Chapters&&title.Length>=3&&title.Length<=8&&!Regex.IsMatch(title,@"[，。；]")){
                string correct=title=="具体实施方法"?"具体实施方式":names.FirstOrDefault(n=>NearTitle(title,n));
                if(correct!=null)Add(p,1,"章节",raw,"疑似错写“"+correct+"”","请核对章节标题。");
            }
            if(key.Length<4){previous="";prior=null;continue;}
            if(paragraphs.ContainsKey(key)){
                Add(p,1,"重复内容",raw.Substring(0,Math.Min(36,raw.Length)),"段落内容重复","忽略段号及空白后与前文相同。",-1,paragraphs[key]);previous="";prior=null;continue;
            }
            paragraphs[key]=p;
            foreach(Match m in Regex.Matches(p.Full,@"[^。！？]+(?:[。！？]|$)")){
                string sentence=Regex.Replace(Source.Clean(m.Value),@"^[\[【［]\d{3,6}[\]】］]","");
                if(sentence.Length>=4&&sentence==previous)
                    Add(p,1,"重复内容",m.Value,"相邻语句重复","请核实是否重复粘贴。",m.Index,prior==p?null:prior);
                previous=sentence;prior=p;
            }
        }
        if(options.Chapters&&complete&&(heads.Count>0||Spec.Count>0)){
            var first=heads.Count>0?heads[0].P:Spec[0];
            for(int i=0;i<names.Length;i++)if(!seen.ContainsKey(i)){
                if(i==3&&!Doc.Lines.Any(p=>p.HeaderKind==3)&&!Spec.Any(p=>Regex.IsMatch(p.Full,@"图\s*[0-9一二三四五六七八九十]")))continue;
                Add(first,1,"章节","","未识别章节 · "+(i==2&&actual==0?"发明内容或实用新型内容":names[i]),"请检查是否漏写标题或使用了非标准名称。粘贴片段可关闭章节检查。",0);
            }
        }
    }
    void SummaryChecks(Lexicon spec){
        if(Abstract.Count==0){
            if(absStart!=null){absStart.Area="说明书摘要";Add(absStart,0,"摘要","","摘要正文为空","已找到摘要标题或页眉，未读到摘要正文。请核实是否为空或仅包含图片。",0);}
            else if(fullSpec||heads.Count>=2)Notes.Add("未提供摘要，暂不判为空白");
            return;
        }
        var first=Abstract[0];string s=Source.Clean(first.Full);
        if(s.Length>1&&s.Length<=80&&(Abstract.Count>1||Spec.Any(p=>p.Area=="说明书"&&Source.Clean(p.Text)==s))&&
            !Regex.IsMatch(s,"[。；，：！？]")&&(s.StartsWith("一种")||Spec.Any(p=>p.Area=="说明书"&&Source.Clean(p.Text)==s)))
            Add(first,1,"摘要",first.Full,"摘要前疑似重复列出名称","请检查首行是否为独立标题。该行暂计入摘要字数。",0);
        Scan(Abstract,spec);
        if(spec.Patterns)foreach(var p in Abstract)
            foreach(Match m in Regex.Matches(p.Full,@"权利要求(?!\s*(?:第)?[0-9一二三四五六七八九十])|[?？]{3,}|【填写】")){
                if(!Lexicon.Words(spec.Ignore).Contains(m.Value))Add(p,1,"摘要",m.Value,"疑似权项用语或占位内容","请核对摘要原文。",m.Index);
            }
    }
    static int Number(string value){
        int n;if(int.TryParse(Narrow(value),out n))return n;
        var s=value.Replace('〇','零').Replace('两','二');int total=0,d=0;
        foreach(char c in s){
            int v="零一二三四五六七八九".IndexOf(c);
            if(v>=0)d=v;else{total+=Math.Max(1,d)*(c=='百'?100:10);d=0;}
        }
        return total+d;
    }
    const string Digits=@"(?:[0-9０-９]{1,4}(?![0-9０-９])|[零〇一二两三四五六七八九十百]{1,6})";
    static readonly Regex IndexToken=new Regex(@"(?<kind>对比例|实施例|表|图)\s*(?<a>"+Digits+@")(?:\s*(?:至|到|[-~～—])\s*(?:\k<kind>)?\s*(?<b>"+Digits+@"))?");
    void Indexes(){
        foreach(string kind in new[]{"图","实施例","对比例","表"}){
            var defs=new SortedDictionary<int,Para>();
            var refs=new Dictionary<int,Para>();
            var sub=new Dictionary<string,Para>();
            foreach(var p in Spec){
                string s=BodyText(p);
                foreach(Match m in IndexToken.Matches(s)){
                    if(m.Groups["kind"].Value!=kind)continue;
                    if(kind=="表"&&m.Index>0&&"代图仪列制电发时".Contains(s[m.Index-1]))continue;
                    int a=Number(m.Groups["a"].Value),b=m.Groups["b"].Success?Number(m.Groups["b"].Value):a;
                    int end=m.Index+m.Length;
                    string before=s.Substring(Math.Max(0,m.Index-16),Math.Min(16,m.Index)),after=s.Substring(end,Math.Min(s.Length-end,30));
                    if(Regex.IsMatch(after,"^(?:种|个|部分|方面|定|致|般|样|项|些|次|类|台)"))continue;
                    bool fig=kind=="图";
                    bool def=fig?p.Area=="附图说明"&&Regex.IsMatch(before,@"^(?:附|如|如附)?$|[；;。及和、与]\s*(?:附)?$"):
                        (m.Index==0||Regex.IsMatch(before,@"^[（(]?\d+[)）.、]\s*$"))&&!Regex.IsMatch(after,@"^\s*(?:中|所示|所述|的|可见|记载|得到|表明|给出|和|与|及|、|至|中所示|制得|相比|显示)");
                    if(!def&&fig&&p.Area!="具体实施方式"&&p.Area!="具体实施例")continue;
                    if(!def&&fig){
                        var grouped=Regex.Match(after,@"^(?:\s*(?:、|，|和|与|及)\s*"+Digits+@")+(?![A-Za-z0-9%℃个毫米])");
                        if(grouped.Success)foreach(Match token in Regex.Matches(grouped.Value,Digits)){
                            int extra=Number(token.Value);
                            if(!refs.ContainsKey(extra))refs[extra]=p;
                        }
                    }
                    if(b<a||b-a>300){Add(p,1,"编号引用",m.Value,"请核对编号区间","区间倒置或跨度过大。");continue;}
                    if(def&&!fig&&b!=a)def=false;
                    for(int n=a;n<=b;n++){
                        if(!def){if(!refs.ContainsKey(n))refs[n]=p;continue;}
                        string suffix=Regex.Match(after,@"^\s*(?:[（(][a-zA-Z][）)]|[a-zA-Z](?![a-zA-Z]))").Value.Trim(' ','（','）','(',')').ToLowerInvariant();
                        string id=n+suffix;
                        if(sub.ContainsKey(id)&&!Regex.IsMatch(before,@"[、和与及]\s*$"))
                            Add(p,1,"编号引用",m.Value,kind+id+" 重复定义","核对是否为不同标题或同一图的分图。",-1,sub[id]);
                        else sub[id]=p;
                        if(!defs.ContainsKey(n))defs[n]=p;
                    }
                }
            }
            if(kind=="图")hasFigTitles=defs.Count>0;
            int last=0;
            foreach(var kv in defs){
                if(kv.Key>last+1)Add(kv.Value,1,kind=="图"?"图号":"编号引用",kind,"未找到"+kind+(last+1)+"的定义","请核对标题编号、合并列举和引用。");
                if(kind=="图"&&heads.Any(h=>h.Rank==4&&h.Content)&&!refs.ContainsKey(kv.Key))
                    Add(kv.Value,3,"图号","图","实施方式未见图"+kv.Key+"的引用","依据附图说明和实施方式文字核对，未识别图片。");
                last=kv.Key;
            }
            if(defs.Count>0||fullSpec||heads.Count>1||heads.Any(h=>h.Rank==4))foreach(var kv in refs)
                if(!defs.ContainsKey(kv.Key))Add(kv.Value,3,"编号引用",kind,"未找到"+kind+kv.Key+"对应的标题","按可读取的文字标题核对，图片内标题、续表和非标准格式请人工确认。");
        }
    }
}
}
