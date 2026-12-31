using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace PatentCheck {
public partial class Review {
    // The resource contains literal relation fragments, not executable regular expressions.
    static readonly Dictionary<char,string[]> Relations=BuildRelations();
    static Dictionary<char,string[]> BuildRelations(){
        string src;
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Collocations.txt")))src=r.ReadToEnd();
        src+=" 与 和 及 的 或 或者 包括 包含 其中 之间 以及 对应于 分别 至少 还包括 中的 上的 内的 下的 上设 下设 内设 用以 用于 基于 根据 按照 通过 在 由 将 是 为 具有 且 作为 从 沿着 沿 所在 处于 固定连接 相连 电连接 相接 相交 抵接 配合 套设 通过 与其 彼此 相互 连接至 进行 生成 发送至 发送给 传输至 等于 大于 小于 不小于 不大于 不超过 高于 低于 获取 得到 采用 依次 依赖于 被配置 被设置 被 分别对应 存储于 记载于 形成为 形成于 指向 关联至 关联于 绑定至 映射到 表征 表示 满足 限定 具有 不包含 不包括 还用于 还包含 还具有 能够 可用于 确定为 用作 确定 选取 提取 输出 输入至 接收 执行 计算 形成 设定为 包含有 所包括 对应 滑动套设于 滑动套设在 卡设于 卡设在 卡接于 套接于 抵接于 抵靠于 转动套设于 铰接于 穿设于 输入 输入到 输入所述 输入预设 输出至 关联 训练 绑定 携带 记录 存储 建立 映射 匹配 连接 控制 采集 处理 识别 分配 选择 筛选 调整 划分 更新 计算 转换 标识 包括以下步骤 相关联 所对应 所关联 所指示 所表示 请求获取 连接于 安装在 依次连接 驱动 作用于 穿过 设置在 啮合 依次穿过 对称布置 同轴设置 同轴连接 同轴安装 同轴布置 同轴转动 同轴固定 同轴配合 依次设置 转动连接 滑动连接 转动设置 延伸至 上方设有 远离 连接到 均匀 之间的 位于 靠近 相对于 可拆卸地连接 螺纹连接 固定于 中 上 下 内 外 时 后 前 向 至 还 被配置成";
        return Regex.Split(src,@"\s+").Where(x=>x!="").Distinct().GroupBy(x=>x[0]).ToDictionary(g=>g.Key,g=>g.OrderByDescending(x=>x.Length).ToArray());
    }
    static readonly Regex Marker=new Regex(@"所\s*述\s*(?:的\s*)?");
    static readonly Regex Cited=new Regex(@"权利要求[0-9０-９、，,至或到和第中任意一项之及任择以及~～—－\-]{1,90}$");
    static readonly Regex Ordinal=new Regex(@"第[一二三四五六七八九十百零〇\d]+$");
    static readonly Regex Compound=new Regex(@"^(?:关联|绑定|映射|匹配|对应|连接|处理|控制|调整|更新|生成|输出|输入|接收|发送|采集|提取|选择|确定|存储|获取|识别|计算|记录|标识|驱动|分配|检测|定位|转换|筛选|执行|传输|固定|配置|安装|支撑|定位|采样|切换|预测|校验|授权|访问|查询|注册|比较|显示|分类|编码|解码)(?:关系|标识|信息|数据|特征|编号|参数|结果|模块|单元|装置|结构|电路|器|件|部|板|孔|管|块|轴|层|端|线|头|信号|指令|策略|规则|条件|方式|方法|模型|程序|设备|系统|平台|路径|阈值|矩阵|系数|函数|序列|列表|集合|记录|节点|位置|方向|次数|地址|通道|过程|状态|模式|接口|区域|请求|响应|时刻|时间|周期|标记|等级|值|表|量|率|度|点|对|集|码|库|链|包|流|项|键|图)");
    static readonly Regex ShortBoundary=new Regex(@"^(?:中(?:间|心|央|断|继|性|频|和|介|位|转|枢|等|空|压|部)|上(?:游|位|下|行|限|层|传|料|表面|端)|下(?:游|位|行|限|层|载|料|端)|内(?:存|容|核|部|径|侧|置|壁)|外(?:部|层|侧|壳|径|置|接)|向(?:量|导)|前(?:端|缀|置|向|景)|后(?:端|缀|置|台|续)|至(?:少|多)|时(?:间|长|序|刻|域|延|隙|钟|段|效)|和(?:谐|频|差)|及(?:时|其)|或门|与门|为例|在(?:线|位)|被动|还原|通过率|关联性|相关性)");
    static readonly Regex NounTail=new Regex(@"^(?:集|库|表|标识|向量|长度|信息|结构|列表|记录|编号|类别|模块|模型|数据|通道|特征|参数|标记|规则|单元|位置|名称|类型|对象|集合|矩阵|关系|序列|路径|索引|文件|节点|接口|版本|分数|装置|控制器|传感器|寄存器|阈值|数量|范围|信号|指令|处理器|权重|系数|区域|标号|样本|地址|结果|标签|模式|层|值|段|对|端|组|器|件|轴|基板|层级|电路|设备|组件|板|块|部|孔|管|腔|支架|座|壳|杆|槽|接头|线|轴承|框架|区域|日志|密度|状态|材料|源|包|流|区|侧|链|图|码|率|线圈|芯片)");
    static readonly Regex Attached=new Regex(@"(?:所述|上述|前述)(?:的)?(?:各个|各|每个|每一|多个|至少一个|至少一个所述|一个或多个|两个|两组|多个所述)?$");
    static readonly Regex LooseLeft=new Regex(@"(?:目标|原始|初始|候选|待处理|待测|预设|历史|当前|基础|基准|第一|第二|第三|输入|输出|上游|下游|左侧|右侧|参考|训练|测试|临时|实际|预测|有效|最终|虚拟|本地|控制|检测|固定|定位|连接|支撑|驱动|导向|限位|滑动|转动|安装|旋转|调节|密封|采样|特征)$");
    static string Link(string phrase,int pos){
        if(pos>=phrase.Length)return "";
        string[] candidates;
        if(!Relations.TryGetValue(phrase[pos],out candidates))return "";
        string rest=phrase.Substring(pos);
        if(ShortBoundary.IsMatch(rest)&&!Regex.IsMatch(rest,@"^(上端|下端|上表面|下表面|内部|内壁|外壁|中部|外侧|内侧|外部)(固定|安装|设有|设置|形成|开设|连接|焊接|分别|均|开有|设于)"))return "";
        if(Compound.IsMatch(rest)&&!Regex.IsMatch(rest,@"^(?:确定结果|生成结果|计算结果|生成信号|获取数据|生成数据|提取特征|执行指令|发送指令|输出信号|接收信号|生成指令)"))return "";
        if(pos>=2&&phrase.Substring(pos-2,2)=="关联"&&Regex.IsMatch(rest,@"^(?:标识|记录|匹配|连接)"))return "";
        if(rest.StartsWith("关联")&&rest.Length==2)return "";
        if(pos>0&&rest[0]=='和'&&"饱求总融".Contains(phrase[pos-1]))return "";
        if(rest.StartsWith("对应的")||rest.StartsWith("关联的"))return rest.Substring(0,2);
        foreach(string s in candidates)if(rest.StartsWith(s,StringComparison.Ordinal))return s;
        return "";
    }
    class Proof {
        public Para Where;
        public bool Partial;
        public string Near;
    }
    // Find a source in the available prefix only. A previous reference is not a definition.
    static Proof MatchSource(string txt,string term,Para p){
        Proof weak=null;
        if(term=="")return null;
        int i=0;
        while((i=txt.IndexOf(term,i,StringComparison.Ordinal))>=0){
            int end=i+term.Length;
            string prev=txt.Substring(Math.Max(0,i-18),Math.Min(18,i));
            string after=txt.Substring(end,Math.Min(txt.Length-end,22));
            i++;
            if(Attached.IsMatch(prev))continue;
            if(prev.Length>0&&Regex.IsMatch(prev,@"[A-Za-z0-9_]$")&&Regex.IsMatch(term,@"^[A-Za-z0-9_]"))continue;
            if(Regex.IsMatch(after,@"^[A-Za-z0-9_]")&&Regex.IsMatch(term,@"[A-Za-z0-9_]$"))continue;
            bool shortened=Ordinal.IsMatch(prev)||LooseLeft.IsMatch(prev);
            bool extended=after!=""&&NounTail.IsMatch(after)&&Link(after,0)=="";
            if(shortened||extended){
                var part=Regex.Match(prev,@"第[一二三四五六七八九十百零〇\d]+$|"+LooseLeft.ToString());
                string extra=extended?NounTail.Match(after).Value:"";
                weak=new Proof{Where=p,Partial=true,Near=part.Value+term+extra};
                continue;
            }
            return new Proof{Where=p,Near=term};
        }
        return weak;
    }
    class Candidate {
        public string Term;
        public string Shorter;
        public bool Unclear;
        public int Length;
    }
    static Candidate Extract(string word,List<string> context){
        if(word=="")return null;
        int cut=word.Length;string relation="";
        bool ordinal=Regex.IsMatch(word,@"^第[一二三四五六七八九十百零〇\d]+");
        int begin=ordinal?Regex.Match(word,@"^第[一二三四五六七八九十百零〇\d]+").Length+1:1;
        var ends=new List<int>();
        for(int k=begin;k<word.Length;k++){
            string op=Link(word,k);
            if(op=="")continue;
            if(k==1&&op.Length==1&&word.Length>2&&!"轴孔杆板泵阀管槽壳片层罩线".Contains(word[0])&&word[0]>=128)continue;
            if(cut==word.Length){cut=k;relation=op;}
            ends.Add(k);
        }
        ends.Add(word.Length);
        // Longer compound terms win only when present on this claim's own ancestry.
        int longest=0;
        foreach(string prior in context){
            if(prior.Length==0)continue;
            int j=longest+1;
            while(j<=word.Length&&prior.IndexOf(word.Substring(0,j),StringComparison.Ordinal)>=0){longest=j;j++;}
            if(longest==word.Length)break;
        }
        if(longest>cut){
            var stop=ends.LastOrDefault(x=>x<=longest&&
                (x==word.Length||Link(word,x)!="")&&
                !Regex.IsMatch(word.Substring(0,x),@"(?:的|与|和|或者|所述|关联生成|还包括|用于|通过|基于|安装于|安装在|连接于|设置在|配置为|包括|进行|对应的)$"));
            if(stop>cut&&context.Any(src=>MatchSource(src,word.Substring(0,stop),null)!=null)&&!(relation=="的"||relation=="和"||relation=="与"||relation=="以及"||relation=="或"||relation=="用于"||relation=="关联"||relation=="包括"))cut=stop;
        }
        string term=word.Substring(0,cut);
        bool unsure=false;string shorter=null;
        if(longest>=2&&longest<cut&&(!ordinal||longest>=begin)){
            string suffix=word.Substring(longest);
            string prefix=word.Substring(0,longest);
            if(Regex.IsMatch(suffix,@"^(关联(?:生成|所述|来自|满足|属于|对应|根据|待|用于|执行|多个|至少|一个|在|由|与|到)|相关联|依次|分别|相互|固定安装|啮合|螺纹连接|电性连接|随之|不再|经由|通过|配置为|进行|分别与|一端设|两端均|均与|上方设|下方设|内转动|沿着|可拆卸地|之间|以使|所依赖|所指示|所表征|所关联|所具有|被配置|作为|携带|满足|对应于|作用于|安装在|滑动连接|转动连接)")){
                term=prefix;
            }else if(!Regex.IsMatch(prefix,@"^(?:第[一二三四五六七八九十\d]+|目标|原始|待处理|初始|多个|候选|第一目标|第二目标|至少一个)$")&&
                !Regex.IsMatch(suffix,@"^(?:[A-Za-z0-9_\-])")){
                shorter=prefix;unsure=true;
            }
        }
        if(term==""||term=="任一项"||term=="之一"||term=="各"||term=="任意一项")return null;
        if(term.Length>26){term=term.Substring(0,26);unsure=true;}
        if(Regex.IsMatch(term,@"^(?:每个|多个|各个|至少一个|各|一个或多个|任一|任意一个)")&&term.Length>2){
            var trimmed=Regex.Replace(term,@"^(?:每个|多个|各个|至少一个|各|一个或多个|任一|任意一个)","");
            if(trimmed.Length>0&&context.Any(s=>s.Contains(trimmed))&&!context.Any(s=>s.Contains(term))){shorter=trimmed;unsure=true;}
        }
        return new Candidate{Term=term,Length=term.Length,Unclear=unsure,Shorter=shorter};
    }
    class Trace{
        public string Bad,Maybe,Good;
        public Proof Source,Weak;
    }
    readonly Dictionary<Para,string> compact=new Dictionary<Para,string>();
    string Compact(Para p){string v;if(!compact.TryGetValue(p,out v))compact[p]=v=Source.Clean(p.Full);return v;}
    Proof ProofOf(Block b,string term){
        Proof weak=null;
        foreach(var p in b.Lines){
            Proof a=MatchSource(Compact(p),term,p);
            if(a==null)continue;
            if(!a.Partial)return a;
            weak=a;
        }
        return weak;
    }
    Trace ResolvePath(int id,string term,Dictionary<int,Trace> memo){
        Trace cached;if(memo.TryGetValue(id,out cached))return cached;
        var block=Map[id];var hit=ProofOf(block,term);string here="权"+id;
        var r=new Trace();memo[id]=r;
        if(hit!=null&&!hit.Partial){r.Source=hit;r.Good=here;return r;}
        foreach(var n in block.Refs.Where(k=>k<id&&Map.ContainsKey(k))){
            var sub=ResolvePath(n,term,memo);
            if(sub.Bad!=null&&r.Bad==null)r.Bad=here+" → "+sub.Bad;
            if(sub.Maybe!=null&&r.Maybe==null){r.Maybe=here+" → "+sub.Maybe;r.Weak=sub.Weak;}
            if(sub.Good!=null&&r.Good==null){r.Good=here+" → "+sub.Good;r.Source=sub.Source;}
        }
        if(r.Good==null&&r.Bad==null&&r.Maybe==null)r.Bad=here;
        if(hit!=null&&r.Bad!=null){r.Weak=hit;r.Maybe=here;r.Bad=null;}
        return r;
    }
    List<Block> Parents(Block block){
        var result=new List<Block>();var seen=new HashSet<int>();var todo=new Queue<Block>();
        todo.Enqueue(block);
        while(todo.Count!=0){
            var b=todo.Dequeue();
            foreach(int n in b.Refs.Where(n=>n<b.Id&&Map.ContainsKey(n)&&seen.Add(n))){
                result.Add(Map[n]);todo.Enqueue(Map[n]);
            }
        }
        return result;
    }
    static int RawLength(string text,int offset,int wanted){
        int index=offset;
        while(index<text.Length&&wanted>0){char c=text[index++];if(!char.IsWhiteSpace(c)&&c!='\u200b')wanted--;}
        return index-offset;
    }
    void CheckAntecedents(){
        foreach(var b in Blocks){
            var ancestors=Parents(b);
            var visible=ancestors.Select(o=>o.Text).ToList();
            var seen=new HashSet<string>();
            string before="";
            var previous=new List<Para>();
            foreach(var p in b.Lines){
                string raw=p.Full;
                foreach(Match m in Marker.Matches(raw)){
                    int offset=m.Index+m.Length;
                    string prior=Source.Clean(raw.Substring(0,m.Index));
                    if(Cited.IsMatch(before+prior))continue;
                    string rest=Source.Clean(raw.Substring(offset,Math.Min(180,raw.Length-offset)));
                    string word=Regex.Match(rest,@"^[\u4e00-\u9fffA-Za-z0-9_\-]{1,64}").Value;
                    if(word==""||Regex.IsMatch(word,@"^(?:权利要求\d+|所述)"))continue;
                    if(Regex.IsMatch(word,@"^(?:根据|基于|利用|将|对|通过|提取|获取|计算|处理|发送|接收|确定|生成|按照|采用|筛选|从)所述"))continue;
                    var context=new List<string>(visible){before,prior};
                    var found=Extract(word,context);if(found==null)continue;
                    string term=found.Term;
                    if(!seen.Add(term))continue;
                    Proof local=MatchSource(prior,term,p);
                    foreach(var line in previous){
                        if(local!=null&&!local.Partial)break;
                        local=MatchSource(Compact(line),term,line)??local;
                    }
                    if(local!=null&&!local.Partial)continue;
                    var paths=new List<string>();var good=new List<string>();
                    Proof exact=null,weak=local;
                    var memo=new Dictionary<int,Trace>();
                    foreach(var n in b.Refs.Where(n=>n<b.Id&&Map.ContainsKey(n))){
                        var r=ResolvePath(n,term,memo);
                        string prefix="权"+b.Id+" → ";
                        if(r.Bad!=null)paths.Add(prefix+r.Bad);
                        if(r.Maybe!=null){weak=weak??r.Weak;paths.Add(prefix+r.Maybe);}
                        if(r.Good!=null){good.Add(prefix+r.Good);exact=exact??r.Source;}
                    }
                    if(b.Refs.Count==0)paths.Add("权"+b.Id+"前文");
                    if(paths.Count==0)continue;
                    Proof near=null;
                    if(found.Shorter!=null){
                        near=MatchSource(prior,found.Shorter,p);
                        foreach(var line in previous)near=near??MatchSource(Compact(line),found.Shorter,line);
                        foreach(var a in ancestors)near=near??ProofOf(a,found.Shorter);
                    }
                    bool uncertain=weak!=null||found.Unclear||Regex.IsMatch(term,@"^(?:多个|任一|各个|至少一个|每个|获取|根据|基于|确定|生成|将|对所述|执行|通过|利用|提取|采集|计算|接收|发送|所述|步骤)");
                    Proof compare=exact??weak??near;
                    string reason="";
                    if(good.Count>0)reason+="已引入 "+string.Join("、",good.Take(2))+"。";
                    reason+=(uncertain?"需核对 ":"未找到明确引入 ")+string.Join("、",paths.Take(4))+"。";
                    if(weak!=null){
                        var variants=Regex.Matches(before+"，"+prior+"，"+string.Join("，",visible),@"第[一二三四五六七八九十百零〇\d]+"+Regex.Escape(term)).Cast<Match>().Select(v=>v.Value).Distinct().Take(3).ToList();
                        reason+="前文有“"+(variants.Count>1?string.Join("”“",variants):weak.Near)+"”，请确认指代是否一致。";
                    }
                    else if(near!=null)reason+="前文有“"+found.Shorter+"”，请确认术语边界或名称是否改变。";
                    else if(uncertain)reason+="该处可能指向前文的步骤、简称或组合，请人工核对。";
                    if(compare==null){
                        foreach(var other in Blocks.Where(o=>o.Id!=b.Id&&!ancestors.Contains(o))){
                            var alt=ProofOf(other,term);
                            if(alt!=null&&!alt.Partial){compare=alt;reason+="权"+other.Id+"有同名表述，未在本项引用链内。";break;}
                        }
                    }
                    int length=RawLength(raw,offset,found.Length);
                    string key=raw.Substring(m.Index,m.Length+length);
                    Add(p,uncertain?3:1,"引用基础",key,"“"+term+"”"+(uncertain?"的指代或切分待核":"疑似缺少引用基础"),reason,m.Index,compare==null?null:compare.Where);
                }
                previous.Add(p);before+=Compact(p)+"，";
            }
        }
    }
}
}



