using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;
namespace PatentCheck {
public class Lexicon {
    public string Strong,Review,Style,Ignore;
    public bool Patterns=true;
    public static string Sales="世界领先 国际领先 全球领先 国内领先 行业领先 国内首创 全球首创 世界首创 填补国内空白 填补国际空白 遥遥领先 无与伦比 畅销全球 性价比最高 市场占有率第一 行业第一 独家首创 业界最强 同行产品低劣 竞品垃圾 一无是处 毫无价值";
    public static string Process="交底书 技术交底 交底材料 交底文件 发明人 设计人 专利代理人 专利代理师 代理机构 本代理所 审查员 审查意见通知书 意见陈述书 审查意见答复 对比文件 检索报告 检索结论 检索结果表明 授权前景 授权概率 授权率 授权把握 建议申请 建议授权 代理人建议 客户反馈 客户提供 客户确认 客户要求 待客户确认 发明点分析 撰写建议 撰写说明 撰写思路 撰写过程 权利要求布局 对应权利要求 后续权利要求实施例 本案代理 本案编号 案件编号 我方认为 贵方提供 内部备注 内部资料 请勿外传 仅供内部使用 以下为修改 修改如下 根据您的要求 希望对您有所帮助 待补充 待确认 待填写 此处补充 请补充 请核实 请确认 删除此段 插入图片 TODO TBD XXX 【待定】";
    public static Lexicon Default(bool claims){
        return new Lexicon{
        Strong=Lines(Sales+" "+Process+" 技术交底书 专利交底 原始交底 补充交底 交底内容 交底资料 发明者 发明团队 撰写人 经办人 代理师 代理公司 专利事务所 技术沟通函 代理意见 客户意见 撰写初稿 初稿修改 检索意见 查新报告 查新结论 检索式 新颖性分析 创造性分析 区别技术特征 对比文献 技术交底材料 预审意见 打回修改 待发明人确认 请发明人确认 需进一步确认 批注内容 修改痕迹 修订标记 见红字 占位符 待替换 待完善 内部讨论 此处插图 按照模板 以上为修改后的"+(claims?" 该 仅 例如 比如 最好是 尤其是 必要时 优选地 更优选地 可选地":"")),
        Review=Lines(claims?
        "优选 诸如 可能 或许 大概 大致 一般而言 视情况 酌情 约 大约 左右 接近 基本上 等 或类似物 之类 较大 较小 较高 较低 较多 较少 较快 较慢 适当 适宜 足够 一定程度 尽量 尽可能 高温 高压 很宽范围 可以":
        "申请人 专利权人 代理人 申请号 公开号 专利号 身份证号 手机号 联系电话 联系方式 电子邮箱 通讯地址 统一社会信用代码 保密资料 商业秘密 内部编号 项目代号 客户名称 公司名称 研发人员 签字盖章 会议纪要 邮件附件 附件详见 见附件 测试账号 真实姓名 真实数据 访问密钥 API密钥 ChatGPT 作为一个AI 作为语言模型 AI生成 大模型生成的内容 显而易见 众所周知 属于现有技术 属于公知常识 本领域公知 属于常规技术手段 容易想到 简单替换 具备创造性 具有创造性 具备新颖性 具有新颖性 不具备创造性 不具备新颖性 完全消除 彻底解决 绝对保证 必然实现 任何情况下 百分之百 零误差 绝无故障 唯一方式 必不可少 具体过程略 此处省略 不再赘述 采用常规方法 采用现有方法实现 适当调整 适当处理 一定程度上 效果更好"),
        Style=Lines(claims?"其 前者 后者 据此 上述 其中 本发明 本实用新型 营销 金融借贷":"本发明 本实用新型 本专利 本提案 营销 金融借贷 在一种具体方式中"),
        Ignore=""};
    }
    public static string Lines(string s){return string.Join("\r\n",s.Split(' ').Distinct());}
    public static string[] Words(string s){return Regex.Split(s??"",@"[\r\n、，]+").Select(x=>x.Trim()).Where(x=>x!="").Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}
    public string[] List(){return new[]{Strong,Review,Style,Ignore};}
}
public class Config{
    public Lexicon Claims=Lexicon.Default(true),Spec=Lexicon.Default(false);
    public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PatentCheck");
    static string file{get{return Path.Combine(Folder,"rules-v1.json");}}
    public static Config Load(){
        if(!File.Exists(file))return new Config();
        var c=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(file));
        if(c==null||c.Claims==null||c.Spec==null)throw new Exception("词库为空");return c;
    }
    public void Save(){
        Directory.CreateDirectory(Folder);
        string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this),new UTF8Encoding(false));
        if(File.Exists(file))File.Replace(tmp,file,file+".bak");else File.Move(tmp,file);
    }
}
public class Finding {
    public Para P,Other;
    public int Offset,Severity;
    public string Key{get;set;} public string Topic{get;set;} public string Detail{get;set;}
    public string Location{get{return P.Place;}}
    public string Level{get{return new[]{"重点","复核","提示"}[Severity];}}
    public string Shade{get{return new[]{"#BE3C39","#A46307","#2665AA"}[Severity];}}
    public string Summary{get;set;}
}
public class Block{
    public int Id; public List<int> Refs=new List<int>();
    public List<Para> Lines=new List<Para>();
    string cached;
    public string Text{get{return cached??(cached=string.Join("",Lines.Select(x=>Source.Clean(x.Full))));}}
}
public class Review{
    public Source Doc;
    public List<Finding> Items=new List<Finding>();
    public List<Block> Blocks=new List<Block>();
    public Dictionary<int,Block> Map=new Dictionary<int,Block>();
    public List<Para> Spec=new List<Para>();
    public List<Para> Abstract=new List<Para>();
    public int AbstractLength;
    public string AbstractStatus{get{return Abstract.Count==0?"未识别到摘要":"摘要 "+AbstractLength+" / 300 字"+(AbstractLength>300?"，超出 "+(AbstractLength-300)+" 字":"");}}
    public List<string> Notes=new List<string>();
    public int MarkCount=0;
    public bool IsClaim;
    public string Title{get{return IsClaim?"权利要求":"说明书";}}
    public override string ToString(){return Doc.Name+"  ·  "+Items.Count+" 条";}
    void Add(Para p,int level,string topic,string key,string title,string desc,int index=-1,Para other=null){
        if(Items.Count>=5000){if(!Notes.Contains("仅列前 5000 条"))Notes.Add("仅列前 5000 条");return;}
        Items.Add(new Finding{P=p,Severity=level,Topic=topic,Key=key,Summary=title,Detail=desc,Offset=index<0?Math.Max(0,p.Full.IndexOf(key,StringComparison.Ordinal)):index,Other=other});
    }
    public static Review Run(Source doc,bool claims,Config cfg){
        var r=new Review{Doc=doc,IsClaim=claims};
        r.Split();
        if(claims){
            if(r.Blocks.Count==0)throw new Exception("未识别到权利要求。请用“1.一种”或“1、根据”等编号，单条无编号权要可用粘贴窗口指定类型。");
            r.Claims();
        }else{
            if(r.Spec.Count==0&&r.Abstract.Count==0)throw new Exception("未识别到说明书正文或摘要。请检查页眉或章节标题，或在粘贴窗口指定类型。");
            r.CheckAbstract();
            r.Figures();
        }
        var active=claims?r.Blocks.SelectMany(b=>b.Lines).ToList():r.Spec;
        r.Scan(active,claims?cfg.Claims:cfg.Spec);
        r.Marks(active);
        r.Items=r.Items.OrderBy(i=>i.Severity).ThenBy(i=>i.P.Index).ThenBy(i=>i.Offset).ToList();
        return r;
    }
    static readonly Regex Header=new Regex(@"^\s*(?:权利要求\s*)?([0-9０-９]{1,4})\s*(?:[.．、。:：)）](?!\d)|\s+(?=一种|根据|如|一项|用于)|(?=一种|根据权利要求|如权利要求))");
    static string Narrow(string s){return Regex.Replace(s,"[０-９]",m=>((char)(m.Value[0]-65248)).ToString());}
    void CheckAbstract(){
        Para hit=null;int position=0;
        foreach(var p in Abstract){
            string t=p.Text;
            for(int i=0;i<t.Length;i++){
                char c=t[i];
                if(char.IsWhiteSpace(c)||char.IsControl(c)||c=='\u200b'||c=='\ufeff'||c=='\u00ad')continue;
                AbstractLength++;
                if(AbstractLength==301){hit=p;position=i+p.Prefix.Length;}
                if(char.IsSurrogatePair(t,i))i++;
            }
        }
        Notes.Insert(0,AbstractStatus);
        if(hit!=null){
            string tail=hit.Full.Substring(position);
            int length=Math.Min(tail.Length,32);
            if(char.IsHighSurrogate(tail[length-1]))length--;
            Add(hit,0,"摘要字数",tail.Substring(0,length),"说明书摘要共 "+AbstractLength+" 字，超出 "+(AbstractLength-300)+" 字",
                "摘要限 300 字，含标点。高亮从第 301 字开始。按非空白字符计，英文字母和数字逐个计入，不含页眉、独立标题与摘要附图。",position);
        }
    }
    void Split(){
        int state=Doc.Mode;
        int lastSection=-1;
        bool explicitClaim=state==1;
        string area="说明书";
        Block b=null;
        var names=new[]{"技术领域","背景技术","发明内容","实用新型内容","附图说明","具体实施方式","具体实施例","说明书","发明的内容"};
        foreach(var p in Doc.LogicalLines()){
            int kind=p.HeaderKind;
            if(lastSection!=p.Section){
                if(kind>0){
                    if(kind!=state){b=null;area="说明书";}
                    state=kind;explicitClaim=state==1;
                }else if(lastSection>=0&&Doc.HeaderInfo!=""){
                    state=Doc.Mode;explicitClaim=false;b=null;area="说明书";
                }
                lastSection=p.Section;
            }
            var line=p.Full;if(string.IsNullOrWhiteSpace(line))continue;
            string t=Source.Clean(line).TrimEnd('：',':');
            var para=Regex.Match(t,@"^[\[【［]\d{3,6}[\]】］]");
            if(para.Success){p.Num=para.Value;t=t.Substring(para.Length);}
            t=t.Trim('【','】');
            if(kind==3)continue;
            if(kind<1){
                if(t=="权利要求书"||t=="权利要求"){state=1;explicitClaim=true;b=null;continue;}
                if(names.Contains(t)){state=2;area=t;b=null;continue;}
                if(t=="摘要"||t=="说明书摘要"){state=4;b=null;continue;}
                if(t=="摘要附图"||t=="说明书附图"){state=3;b=null;continue;}
                if(para.Success&&state==1&&Doc.Mode!=1){state=2;b=null;}
            }else{
                if(kind==2&&names.Contains(t)){area=t;continue;}
                if(kind==1&&(t=="权利要求书"||t=="权利要求"))continue;
                if(kind==4&&(t=="摘要"||t=="说明书摘要"))continue;
            }
            if(state==4){
                if(Abstract.Count==0){
                    var start=Regex.Match(p.Text,@"^\s*(?:说明书摘要|摘要)\s*[：:]\s*");
                    if(start.Success){p.Text=p.Text.Substring(start.Length);p.InParagraph+=start.Length;}
                }
                if(!string.IsNullOrWhiteSpace(p.Text)){p.Area="说明书摘要";Abstract.Add(p);}
                continue;
            }
            if(state==3)continue;
            var m=Header.Match(line);
            bool likely=m.Success&&Regex.IsMatch(line.Substring(m.Length).TrimStart(),@"^(一种|根据|如权利要求|用于|一项|一[个种]|[^\n。]{1,60}其特征在于)");
            if(!m.Success&&state==0&&IsClaim&&Blocks.Count==0&&t.StartsWith("一种")&&t.Contains("其特征在于"))state=1;
            if(m.Success&&(state==1||(kind<=0&&Doc.Mode!=2&&likely&&(state==0||(!explicitClaim&&state==2&&m.Groups[1].Value=="1"&&area=="说明书")||(state==2&&m.Groups[1].Value=="1"&&line.Contains("其特征在于")))))){
                state=1;
                b=new Block{Id=int.Parse(Narrow(m.Groups[1].Value))};Blocks.Add(b);
                if(!Map.ContainsKey(b.Id))Map.Add(b.Id,b);
            }
            if(state==1){
                if(b==null){b=new Block{Id=1};Blocks.Add(b);if(!Map.ContainsKey(1))Map.Add(1,b);Notes.Add("首条缺少可识别编号，暂按权1检查");}
                p.Claim=b.Id;p.Area="权利要求";b.Lines.Add(p);
            }else if(state!=3){p.Area=area;Spec.Add(p);}
        }
        if(!IsClaim&&state==1&&Spec.Count==1&&Spec[0].HeaderKind<=0&&Spec[0].Text.Length<60)Spec.Clear();
        if(Doc.HeaderInfo!="")Notes.Add(Doc.HeaderInfo);
        if(Doc.Changes>0)Notes.Add("按修订后正文检查");
        if(Doc.UncertainLists)Notes.Add("复杂自动编号请核对");
    }
    void Scan(List<Para> lines,Lexicon lex){
        var rules=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);int level=0;
        foreach(string list in lex.List()){
            foreach(string word in Lexicon.Words(list)){
                if(word.Length>160)throw new Exception("词条过长，请每行填写一个词条。");
                if(level==3||!rules.ContainsKey(word))rules[word]=level;
            } level++;
        }
        var keys=rules.Keys.OrderByDescending(v=>v.Length).ToArray();
        var re=keys.Length>0?new Regex(string.Join("|",keys.Select(Regex.Escape)),RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromSeconds(3)):null;
        var patterns=IsClaim?new[]{@"如(?:附)?图\s*[0-9一二三四五六七八九十]+(?:所示)?|如说明书[^，。；]{0,20}所述"}:
          new[]{@"(?:如|根据|按照)?权\s*(?:利\s*要\s*求\s*)?(?:第\s*)?[0-9０-９一二三四五六七八九十Xx]+(?:\s*(?:至|到|或|和|、|[-~—～])\s*[0-9０-９一二三四五六七八九十]+)*(?:中任一项|所述|实施例)?|(?:独立权利要求|从属权利要求|独权|从权|权要)(?:实施例)?",
            @"(?<![A-Za-z0-9])(?:[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}|1[3-9]\d{9}|\d{17}[\dXx])(?![A-Za-z0-9])|[A-Za-z]:\\(?:Users|用户)\\[^\\\s，。]+|(?:sk-|AKIA)[A-Za-z0-9_-]{15,}",
            @"(?:CN|US|EP|WO|JP)\s*\d{6,13}[A-Z]\d?",@"(?:\*{2}[^*。\r\n]{1,25}\*{2}|【(?:请|待|此处)[^】]{1,30}】|##+\s*\S+)"};
        var regexes=patterns.Select(v=>new Regex(v,RegexOptions.IgnoreCase,TimeSpan.FromSeconds(2))).ToArray();
        foreach(var p in lines){
            string s=p.Full;
            var ignore=Lexicon.Words(lex.Ignore);
            if(re!=null)foreach(Match m in re.Matches(s)){
                int z=rules[m.Value];if(z==3)continue;
                string next=s.Substring(m.Index+m.Length,Math.Min(3,s.Length-m.Index-m.Length));
                string prev=m.Index==0?"":s.Substring(m.Index-1,1);
                if(m.Value=="等"&&(Regex.IsMatch(next,"^(于|效|级|待|距|比|分|价|同|长|高|离子|温|压|式|量)")||Regex.IsMatch(prev,"[相均对不恒]")))continue;
                if(m.Value=="约"&&(Regex.IsMatch(next,"^(束|定|简|分)")||Regex.IsMatch(prev,"[合节规签制]")))continue;
                if(m.Value=="其"&&Regex.IsMatch(next,"^(特征|他|它|余|次|中|一|二|实)"))continue;
                if(m.Value=="优选"&&prev=="择")continue;
                if(m.Value=="可"&&Regex.IsMatch(next,"^(靠|读|用性|执行文件|行性|见光|变电阻)"))continue;
                string tip=z==0?"核对是否含宣传、贬低、内部撰写信息或词库禁用表达。":z==1?"结合语境核对范围、技术依据和保密要求。":"按个人撰写习惯复核，必要时保留。";
                if(IsClaim&&(m.Value=="该"||m.Value=="仅"))tip="个人权要规范要求避用此字，请核对指代或改写为明确的技术条件。";
                if(m.Value=="本发明"||m.Value=="本专利"||m.Value=="本实用新型")tip="按个人习惯统一使用“本申请”。";
                Add(p,z,"词库",m.Value,"命中“"+m.Value+"”",tip+" 词库命中不等于法定缺陷。",m.Index);
            }
            if(lex.Patterns)for(int n=0;n<regexes.Length;n++){
                if(n==2&&p.Area!="背景技术")continue;
                foreach(Match m in regexes[n].Matches(s)){
                    if(ignore.Contains(m.Value))continue;
                    string msg=IsClaim?"引用了说明书或附图，核实是否绝对必要":new[]{"说明书含权项引用或布局用语","疑似联系方式、个人信息、路径或密钥","背景技术含文献号，核对个人写作要求","疑似草稿标记"}[n];
                    Add(p,n==2||IsClaim?1:0,n==1?"敏感信息":"正文规范",m.Value,msg,n==0&&!IsClaim?"请直接描述技术对象和步骤，删除权项编号。":"请核对原文，确认是否应保留。",m.Index);
                }
            }
            foreach(Match m in Regex.Matches(s,@"([，。：；、])\1+|的的|所述所述|包括包括|进行进行|根据根据|通过通过|以及以及|所述的所述"))
                Add(p,1,"文字",m.Value,"疑似重复文字或标点","核对是否误输入。",m.Index);
        }
    }
    void Claims(){
        var parse=new Regex(@"(?:根据|如|按照|依照|依据)?权利要求(?<ref>\d+(?:(?:至|到|或|和|及|以及|、|~|～|－|-|—|，|,|或是|或者)(?:权利要求)?\d+)*)");
        foreach(var b in Blocks){
            var p=b.Lines.First();
            if(Map[b.Id]!=b)Add(p,0,"编号",b.Id.ToString(),"权项编号重复","存在多个权"+b.Id+"。",0,Map[b.Id].Lines[0]);
            if(b.Id!=Blocks.IndexOf(b)+1)Add(p,1,"编号",b.Id.ToString(),"权项编号不连续","核对缺号、顺序和自动编号，片段检查可忽略。");
            string t=Narrow(b.Text);
            var m=parse.Match(t);
            if(m.Success){
                var refs=m.Groups["ref"].Value;
                foreach(Match x in Regex.Matches(refs,@"(\d+)(?:[至到~～－—-](?:权利要求)?(\d+))?")){
                    int a=0,c=0;
                    if(!int.TryParse(x.Groups[1].Value,out a)||a>9999){Add(p,0,"引用关系",x.Value,"编号无法解析","请核对权项编号。");continue;}
                    c=a;
                    if(x.Groups[2].Success&&(!int.TryParse(x.Groups[2].Value,out c)||c<a||c-a>300)){
                        Add(p,0,"引用关系",x.Value,"引用区间异常","请核对引用区间。");continue;
                    }
                    for(int n=a;n<=c;n++)if(!b.Refs.Contains(n))b.Refs.Add(n);
                }
                foreach(int n in b.Refs){
                    string issue=n==b.Id?"引用自身":n>b.Id?"引用在后权项":!Map.ContainsKey(n)?"引用的权项不存在":null;
                    if(issue!=null)Add(p,0,"引用关系","权利要求",issue+" · 权"+n,"只能引用在前且存在的权项。检查是否仅粘贴了部分权要。");
                    else if(b.Refs.Count>1&&Map[n].Refs.Count>1)Add(p,0,"引用关系","权利要求","多项从权引用多项从权","被引用的权"+n+"已引用多项权利要求，请调整引用关系。",-1,Map[n].Lines[0]);
                }
                if(b.Refs.Count>1&&!Regex.IsMatch(t.Substring(m.Index,Math.Min(t.Length-m.Index,m.Length+10)),@"或|任一|任意一|任意之?一"))
                    Add(p,0,"引用关系","权利要求","多项引用未识别到择一表述","检查是否应使用“或”或“任一项”。");
            }else if(Regex.IsMatch(t,@"(根据|如|按照)权利要求"))Add(p,1,"引用关系","权利要求","引用编号未识别","请核对编号写法。");
            if(Regex.Matches(t,"包括").Count>1)Add(p,2,"撰写习惯","包括","同一权项多次使用“包括”","根据实际层级决定是否合并。");
        }
        if(Blocks.Count>500)throw new Exception("权项过多，请分段检查。");
        foreach(var b in Blocks){
            string before="";
            foreach(var p in b.Lines){
                foreach(Match m in Regex.Matches(p.Full,@"所述\s*")){
                    string earlier=before+Source.Clean(p.Full.Substring(0,m.Index));
                    string rest=Source.Clean(p.Full.Substring(m.Index+m.Length));
                    if(Regex.IsMatch(earlier,@"权利要求[0-9０-９、至或到和第中任意一项之及~～—\-]{1,50}$")&&(rest.StartsWith("的")||rest.StartsWith("之")))continue;
                    if(rest.StartsWith("的"))rest=rest.Substring(1);
                    string term=Term(rest,earlier,b);
                    if(term.Length==0||Has(earlier,term))continue;
                    var missing=new List<string>();
                    if(b.Refs.Count==0)missing.Add("权"+b.Id+"前文");
                    var memo=new Dictionary<int,string>();
                    foreach(int n in b.Refs.Where(k=>k<b.Id&&Map.ContainsKey(k))){
                        string path=Missing(n,term,memo);
                        if(path!=null)missing.Add("权"+b.Id+" → "+path);
                    }
                    if(missing.Count==0)continue;
                    var other=Blocks.FirstOrDefault(o=>o.Id!=b.Id&&Has(o.Text,term));
                    string reason="未找到“"+term+"”的路径为 "+string.Join("、",missing.Take(5))+"。";
                    if(other!=null)reason+="权"+other.Id+"出现同名表述。";
                    reason+=" 请核实术语切分、同义词和引用关系，避免直接改变保护范围。";
                    var key=Regex.Match(p.Full.Substring(m.Index),@"^所述\s*"+string.Join(@"\s*",term.Select(x=>Regex.Escape(x.ToString())))).Value;
                    Add(p,1,"引用基础",key==""?"所述":key,"“"+term+"”疑似缺少引用基础",reason,m.Index,other==null?null:other.Lines.FirstOrDefault(l=>Source.Clean(l.Full).Contains(term)));
                }
                before+=Source.Clean(p.Full);
            }
        }
    }
    bool Has(string text,string term){
        if(!text.Contains(term))return false;
        if(Regex.IsMatch(term,@"^第[一二三四五六七八九十\d]+"))return true;
        return Regex.IsMatch(text,@"(?<!第[一二三四五六七八九十\d])"+Regex.Escape(term));
    }
    string Missing(int n,string term,Dictionary<int,string> memo){
        if(memo.ContainsKey(n))return memo[n];
        var b=Map[n];string path=null;
        if(!Has(b.Text,term)){
            if(b.Refs.Count==0)path="权"+n;
            foreach(int k in b.Refs.Where(k=>k<n&&Map.ContainsKey(k))){
                string parent=Missing(k,term,memo);
                if(parent!=null){path="权"+n+" → "+parent;break;}
            }
        }
        memo[n]=path;return path;
    }
    string Term(string rest,string earlier,Block b){
        var word=Regex.Match(rest,@"^[\u4e00-\u9fffA-Za-z0-9_-]{1,48}").Value;
        if(word=="")return "";
        var match=Regex.Match(word,@"(?<=.)(?:中的|之间|之中|至少|以及|或者|分别|的|与|和|或|及|内的|中|上设|下设|还包括|包括|包含|具体为|设置有|设有|安装有|位于|用于|被配置|通过|基于|按照|根据|进行|执行|生成|输出|输入至|发送至|传输至|连接于|连接至|连接有|相连|固定于|构成|组成|具有|为|是|满足|等于|小于|大于|不小于|不大于|不超过|得到|确定|采用|对应|匹配于|存储有|接收|计算|选取|获取|提取|作为|能够|还包含|在|由|将|向|对其|被)");
        string term=match.Success?word.Substring(0,match.Index):word;
        int longest=0;
        for(int i=1;i<=word.Length;i++){
            string frag=word.Substring(0,i);
            if(!earlier.Contains(frag)&&!Blocks.Any(k=>k.Id<b.Id&&k.Text.Contains(frag)))break;
            longest=i;
        }
        if(longest>term.Length)term=word.Substring(0,longest);
        else if(longest>=2&&longest<term.Length&&Regex.IsMatch(term.Substring(longest),@"^(相|处于|经|连|装|固定|呈|均|沿|至|间|以|内|上|下|外|可|从|设置|划分|分为|形成|更新|选择|调整|建立|发送|应用|转换|排序|分配|存储|并|不|为空|时|构建|筛选|依次|检测|需要|完成|包括|还|表征|表示|控制|获取|有|具有|所|分布|按照|至少|采用)"))term=term.Substring(0,longest);
        if(term.Length==1&&word.Length>1&&longest<2)term=Regex.Split(word,@"的|与|以及|进行|包括|为|和|用于")[0];
        if(term.Length>26||term==""||term=="任一项"||term=="之一"||term=="各")return "";
        return term;
    }
    class Mark{public Para P;public string Name,Id,Raw;public int At;}
    static readonly Regex Breaks=new Regex(@"(?:还包括|包括|通过|根据|所述|上述|分别|设有|具有|设置有|构成|以及|对应|用于|连接至|连接有|安装有|安装于|位于|设置于|设置在|固定于|连接于|第一方面|如图|如|由|在|为|是|向|与|将|或|和|及|从|把|于|的|有|至|使|该|所示|各个|一个|两个|多个|至少一个|至少两个|其中|沿着|沿|对|当|则|包含|图中|一种|带有|取自|构造有|称为|连接到|采用|驱动了|参见)");
    static readonly Regex Pair=new Regex(@"(?<name>[\u4e00-\u9fffA-Za-z]{1,38})[ \t]*(?:[（(][ \t]*)?(?<id>\d{1,5}[a-zA-Z]?)(?![a-zA-Z\d]|[.．]\d|[%％℃°年月日个次倍层组种项段页秒伏米毫米])(?:[）)])?");
    void Marks(List<Para> active){
        var all=new List<Mark>();
        foreach(var p in active){
            foreach(Match m in Pair.Matches(p.Full)){
                string raw=m.Groups["name"].Value;
                string name=Breaks.Split(raw).Last();
                var numbered=Regex.Match(raw,@"第[一二三四五六七八九十]+[^第]{1,16}$");
                if(numbered.Success&&numbered.Value.Length<=name.Length)name=numbered.Value;
                if(name.Length==0||name.Length>20||Regex.IsMatch(name,@"(图|表|第|附图|步骤|实施例|示例|实施方式|权利要求|序号|编号|公式|式|段落|标号|权|数字|图示|参数|温度|时间|范围|阈值|大小|等于|大于|小于|达到|低于|高于|大约|约|为|共|每|版本|约为|长度|直径|数量|距离|至少|最多|不超过|[a-zA-Z])$|^[一二三四五六七八九十]+$"))continue;
                string id=m.Groups["id"].Value;
                int at=m.Index+raw.Length-name.Length;
                string key=p.Full.Substring(at,m.Length-raw.Length+name.Length);
                all.Add(new Mark{P=p,Name=name,Id=id,At=at,Raw=key});
                if(IsClaim&&!Regex.IsMatch(key,@"[（(]\s*\d+[A-Za-z]?[）)]"))
                    Add(p,1,"标号格式",key,"疑似附图标记未加括号","如为附图标记，权利要求中应写作“"+name+"（"+id+"）”。",at);
            }
            foreach(Match m in Regex.Matches(p.Full,@"(?:^|[，,；;：:、。\s])(?<id>\d{1,5}[A-Za-z]?)\s*[-—.．：:、－]\s*(?<name>[\u4e00-\u9fffA-Za-z]{1,18})(?=[，,；;。：:\s、]|$)")){
                string name=m.Groups["name"].Value;
                if(p.Claim>0||Regex.IsMatch(name,"^(一种|根据|如权利要求|所述|获取)"))continue;
                all.Add(new Mark{P=p,Name=name,Id=m.Groups["id"].Value,At=m.Index,Raw=m.Value});
            }
        }
        MarkCount=all.Select(a=>a.Id).Distinct().Count();
        foreach(bool byName in new[]{true,false}){
            foreach(var g in all.GroupBy(a=>byName?a.Name:a.Id)){
                var sub=g.GroupBy(a=>byName?a.Id:a.Name).OrderByDescending(k=>k.Count()).ToList();
                var first=sub[0].First();
                foreach(var k in sub.Skip(1)){
                    var x=k.First();
                    string title=byName?g.Key+"对应标号 "+first.Id+" 和 "+x.Id:"标号 "+g.Key+" 对应“"+first.Name+"”和“"+x.Name+"”";
                    bool alias=!byName&&(x.Name.EndsWith(first.Name)||first.Name.EndsWith(x.Name));
                    Add(x.P,alias?1:0,"标号冲突",x.Raw,title,
                        "“"+first.Raw.Trim()+"”共 "+sub[0].Count()+" 处，“"+x.Raw.Trim()+"”共 "+k.Count()+" 处。请对照附图核实同一部件的名称和标号。不同实例或简称可忽略。",x.At,first.P);
                }
            }
        }
    }
    void Figures(){
        var steps=new Dictionary<string,Para>();var figs=new Dictionary<int,Para>();
        foreach(Para p in Spec){
            string s=Regex.Replace(p.Full,@"^\s*(?:[\[【［]\d+[\]】］]\s*)?","");
            Match m=Regex.Match(s,@"^(?:步骤\s*)?[Ss]\s*(\d{2,5})\s*[,，、:：.．]\s*(.+)");
            if(m.Success){
                string id=m.Groups[1].Value;
                if(steps.ContainsKey(id)&&Source.Clean(steps[id].Full)!=Source.Clean(p.Full))
                    Add(p,1,"步骤编号","S"+id,"S"+id+" 重复定义","请核对两处步骤是否一致。",-1,steps[id]);
                else steps[id]=p;
            }
            foreach(Match f in Regex.Matches(s,@"(?:附)?图\s*(\d{1,4})(?!\d)")){
                int id=int.Parse(f.Groups[1].Value);
                if(!figs.ContainsKey(id))figs.Add(id,p);
            }
        }
        int last=0;
        foreach(int n in figs.Keys.OrderBy(v=>v)){
            if(n>last+1)Add(figs[n],1,"图号","图"+n,"未找到图"+(last+1)+"的文字引用","请核对图号连续性与合并引用。图片本身未识别。");
            last=n;
        }
        last=0;
        foreach(var key in steps.Keys.OrderBy(k=>int.Parse(k))){
            int n=int.Parse(key);
            if(n>last+1&&n/100==last/100&&last>0)Add(steps[key],1,"步骤编号","S"+key,"步骤跳号 S"+last+" → S"+key,"请核对是否漏写步骤。");
            last=n;
        }
    }
}
}



