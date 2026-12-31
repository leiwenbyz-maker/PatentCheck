using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PatentCheck {
public sealed class Policy {
    public int Type,Mode;
    public int NumberLimit=10,FirstLimit=450,EachLimit,TotalLimit;
    public bool Style=true,Spacing=true,Chapters=true,Ordinal=true;
    public static readonly string[] Types={"自动识别","发明","实用新型"};
    public static readonly string[] Modes={"内部质检稿","客户确认稿","正式递交稿"};
    public void Validate(){
        if(Type<0||Type>2)Type=0;
        if(Mode<0||Mode>2)Mode=0;
        if(NumberLimit<0||NumberLimit>500)NumberLimit=10;
        if(FirstLimit<0||FirstLimit>1500000)FirstLimit=450;
        if(EachLimit<0||EachLimit>1500000)EachLimit=0;
        if(TotalLimit<0||TotalLimit>1500000)TotalLimit=0;
    }
}
public partial class Review {
    Policy options;
    int actual;
    public string Profile="";
    public int ClaimLength;
    void ResolveType(){
        actual=options.Type;
        if(actual==0){
            var headings=heads.Where(h=>h.Rank==2).Select(h=>h.Name.Contains("实用新型")?2:1).Distinct().ToList();
            if(headings.Count==1)actual=headings[0];
            else if(headings.Count==0){
                bool invention=false,utility=false;
                foreach(var p in Spec.Concat(Abstract).Concat(Blocks.SelectMany(b=>b.Lines))){
                    invention|=p.Full.Contains("本发明");utility|=p.Full.Contains("本实用新型");
                }
                if(invention!=utility)actual=invention?1:2;
            }
        }
        Profile=Policy.Modes[options.Mode]+" · "+(actual==0?"类型未定":Policy.Types[actual])+(options.Type==0?"（自动）":"");
        Notes.Insert(0,Profile);
    }
    void Forms(List<Para> active,Config cfg){
        if(IsClaim)ClaimForms();
        else{Chapters();Indexes();SummaryChecks(cfg.Spec);}
        var scope=IsClaim?active:active.Concat(Abstract).ToList();
        foreach(var p in scope){
            string s=p.Full;
            string wrong=actual==1?"本实用新型":actual==2?"本发明":null;
            if(wrong!=null&&s.Contains(wrong))Add(p,0,"申请类型",wrong,"与所选或识别的申请类型不符","当前为"+Policy.Types[actual]+"，请核实“"+wrong+"”是否属于本案自称。");
            if(!IsClaim&&s.Contains("其特征在于")&&cfg.Spec.Patterns&&!cfg.Spec.List().SelectMany(v=>Lexicon.Words(v)).Any(v=>v.Contains("其特征在于")&&s.Contains(v)))
                Add(p,1,"正文规范","其特征在于","可能残留权利要求句式","核实是否从权利要求复制后尚未调整。");
            if(options.Spacing)Spacing(p);
            foreach(Match m in Regex.Matches(s,@"错误[!！]\s*(?:未找到引用源|未定义书签|找不到引用源|无法找到引用源)|Error!\s*(?:Reference source not found|Bookmark not defined)",RegexOptions.IgnoreCase))
                Add(p,0,"域错误",m.Value,"发现失效的 Word 引用","检查书签和交叉引用，并在 Word 中更新域。",m.Index);
            foreach(Match m in Regex.Matches(s,@"[\uFFFD\u200B\uFEFF\u2060\u00AD\u0000-\u0008\u000E-\u001F]+|[?？]{3,}"))
                Add(p,1,"特殊字符",m.Value,"疑似乱码、占位符或不可见字符","请核实字符及其两侧的文字。首字符编码 U+"+((int)m.Value[0]).ToString("X4")+"。",m.Index);
        }
        if(IsClaim)foreach(var b in Blocks)Pairs(b.Lines);
        else {foreach(var p in Spec)Pairs(new[]{p});Pairs(Abstract);}
        if(options.Ordinal)Ordinals(active);
        
        Audit();
    }

    void ClaimForms(){
        foreach(var b in Blocks){
            Para first=b.Lines.First(),last=b.Lines.Last();
            int stops=0,len=0;
            foreach(var p in b.Lines){
                string s=p.Full;
                int off=p==first?Header.Match(s).Length:0;
                string body=s.Substring(off);
                len+=Source.Clean(body).Count(ch=>!char.IsLowSurrogate(ch));
                foreach(Match m in Regex.Matches(body,"。")){
                    if(++stops==2)Add(p,0,"权项标点","。","本项含多个中文句号","请核实是否提前结束了权利要求，或漏写了下一项编号。",off+m.Index);
                }
                foreach(Match m in Regex.Matches(s,@"所述\s*该|该\s*所述|该该|(?:任意?一项)(?:中|的)?(?:任意?一项)|(?:任意?一项)中任意?一项|权利要求\s*\d+\s*(?:至|到|或|、|和|～|~|-)\s*(?=所述|中任|的|，|。|$)"))
                    Add(p,1,"权项句式",m.Value,"指代重复或引用句式不完整","核对指代词和权项编号是否完整。",m.Index);
                if(actual==2){
                    var match=Regex.Match(s,@"包括以下步骤|执行以下步骤|制备方法|一种[^，。；]{0,32}方法(?=[，。；])");
                    if(match.Success)Add(p,1,"申请类型",match.Value,"实用新型中出现方法用语","请核实所限定的保护对象。",match.Index);
                }
            }
            string tail=last.Full.TrimEnd();
            if(!tail.EndsWith("。"))Add(last,0,"权项标点",tail.Substring(tail.Length-1),stops==0?"本项缺少中文句号，末尾标点异常":"本项末尾不是中文句号","按完整权项核对最后一个字符。仅粘贴片段时请忽略。",tail.Length-1);
            ClaimLength+=len;
            int limit=b.Id==1&&options.FirstLimit>0?options.FirstLimit:options.EachLimit;
            if(limit>0&&len>limit)Add(first,2,"篇幅","", "权"+b.Id+" 共 "+len+" 字，超过设定的 "+limit+" 字","不计权项编号和空白，标点计入。阈值是个人设置。",0);
        }
        if(options.NumberLimit>0&&Blocks.Count>options.NumberLimit)Add(Blocks[options.NumberLimit].Lines.First(),2,"篇幅","","共 "+Blocks.Count+" 项，超过设定的 "+options.NumberLimit+" 项","请按案件需要核对权项数量。",0);
        if(options.TotalLimit>0&&ClaimLength>options.TotalLimit)Add(Blocks.First().Lines.First(),2,"篇幅","","权要共 "+ClaimLength+" 字，超过设定的 "+options.TotalLimit+" 字","各项正文字数之和，不计编号及空白。",0);
        Notes.Add("权要合计 "+ClaimLength+" 字");
    }
    static void Each(string s,string pattern,Action<Match> visit){
        foreach(Match m in Regex.Matches(s,pattern))visit(m);
    }
    void Spacing(Para p){
        string s=p.Full;
        Each(s,@"(?<=[\u4e00-\u9fff])[,:;](?=[\u4e00-\u9fff])|(?<=[\u4e00-\u9fff])[,;:](?=\s*$)|[，；、：][，；、。：](?<!，，|；；|、、|：：)",m=>
            Add(p,2,"标点",m.Value,"中英文标点混用或组合异常","请核对是否为中文正文，公式、代码等可保留。",m.Index));
        Each(s,@"(?<=\S)(?:[ \u3000]{2,}|\u3000)(?=\S)|(?<=\d) (?=\d)",m=>
            Add(p,3,"空格",m.Value,"正文中有异常空格","排版对齐或数字分组可忽略。",m.Index));
    }
    const string Opens="（(【[《“‘「『{";
    const string Closes="）)】]》”’」』}";
    class Bracket {public Para P;public int At,Kind;}
    void Pairs(IEnumerable<Para> group){
        var stack=new Stack<Bracket>();
        foreach(var p in group){
            string s=p.Full;
            int start=p.Claim>0&&Map.ContainsKey(p.Claim)&&Map[p.Claim].Lines[0]==p?Header.Match(s).Length:0;
            for(int i=start;i<s.Length;i++){
                int open=Opens.IndexOf(s[i]),close=Closes.IndexOf(s[i]);
                if(open>=0){stack.Push(new Bracket{P=p,At=i,Kind=open});continue;}
                if(close<0)continue;
                if(stack.Count==0){Add(p,1,"符号配对",s[i].ToString(),"未找到配对的左符号","请核对跨段引文、编号或公式区间。",i);continue;}
                var left=stack.Pop();
                if(left.Kind!=close){
                    if(left.P==p&&i-left.At<90&&Regex.IsMatch(s.Substring(left.At,i-left.At+1),@"^[（(\[]\s*[-+∞\d.]+\s*[,，]\s*[-+∞\d.]+\s*[）)\]]$"))continue;
                    Add(p,1,"符号配对",s[i].ToString(),"成对符号类型或嵌套顺序异常","左符号为“"+Opens[left.Kind]+"”，请核对右符号。",i,left.P==p?null:left.P);
                }
            }
        }
        foreach(var a in stack.Take(20))Add(a.P,1,"符号配对",Opens[a.Kind].ToString(),"未找到配对的右符号","请核实是否跨段引用或遗漏结束符。",a.At);
    }
    void Ordinals(List<Para> scope){
        string all=string.Join("，",scope.Select(p=>Source.Clean(p.Full)));
        var used=new HashSet<string>();
        foreach(var p in scope)foreach(Match m in Regex.Matches(p.Full,@"第[二三四五六七八九十２-９2-9][\u4e00-\u9fffA-Za-z]{0,20}?(?:模块|单元|装置|信号|组件|部件|通道|阈值|接口|电机|支架|参数|电路|数据|指令|端口|基板|传感器|结构|区域|步骤|层|轴|板|孔)")){
            string name=m.Value.Substring(2);
            if(Regex.IsMatch(name,"[的与和及或第]|用于|包括|所述")||!used.Add(name)||all.Contains("第一"+name)||all.Contains("第1"+name)||all.Contains("第１"+name))continue;
            Add(p,3,"序数",m.Value,"未检出对应的“第一"+name+"”","仅按当前检查范围内的名称匹配，合并列举、简称或片段请人工核实。",m.Index);
        }
    }
}
}
