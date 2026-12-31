using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace PatentCheck {
public static class ClaimTerms {
    public const string High="权力要求 所诉 私服电机 侧璧 小与 连扳 练成一体 固接于有 的之间 与之间 伸缩退 山开设 最尤其是";
    public const string Check="特别是 尤其 接近于 相近 近似 类似 约等 但不限于 一项或多项 可选 可选的 可选择地 可选择的 有利的是 有利地是 所说的 其他类型 特定类型 主要 市售 现有技术";
    public const string Light="安装与 连接与 抵接与 贴附与 附接与 固定与 正对与 分别于 固定由 转棍 电信连接 花建 想接";
    static readonly Dictionary<string,string> Fix=new Dictionary<string,string>{
        {"权力要求","权利要求"},{"所诉","所述"},{"私服电机","伺服电机"},{"侧璧","侧壁"},{"小与","小于"},{"连扳","连板"},
        {"练成一体","连成一体"},{"固接于有","固接于或固接有"},{"伸缩退","伸缩腿"},{"山开设","上开设"},{"最尤其是","尤其是"},
        {"转棍","转辊"},{"电信连接","电性连接"},{"花建","花键"},{"想接","相接"},{"固定由","固定有"}
    };
    public static void Upgrade(Lexicon lex){
        var used=new HashSet<string>(lex.List().SelectMany(s=>Lexicon.Words(s)),StringComparer.OrdinalIgnoreCase);
        Func<string,string,string> append=(current,words)=>string.Join("\r\n",Lexicon.Words(current).Concat(words.Split(' ').Where(t=>used.Add(t))));
        lex.Strong=append(lex.Strong,High);
        lex.Review=append(lex.Review,Check);
        lex.Style=append(lex.Style,Light);
    }
    public static bool Exempt(string word,string next,string prev){
        if(word=="左右"&&Regex.IsMatch(next,@"^(方向|两侧|侧|两端|移动|对称|边|滑动|摆动|旋转|位置|相邻|设置|端)"))return true;
        if(word=="近似"&&Regex.IsMatch(next,"^(算法|值|函数|度|计算|法|模型|估计|搜索|解|拟合|误差|最近邻)"))return true;
        if(word=="类似"&&Regex.IsMatch(next,"^(度|性|物)"))return true;
        if(word=="可选"&&Regex.IsMatch(next,"^(择|号|项|中|参数|字段|集合|区域|资源|通道|对象|数量|列表|文件)"))return true;
        if(word=="约等"&&prev=="合")return true;
        if(word=="连接与"&&Regex.IsMatch(next,"^(断开|否|分离|拆卸|释放|解除)"))return true;
        if(word=="小与"&&prev=="大")return true;
        if(word=="固定由"&&Regex.IsMatch(next,"^(所述|第一|第二|该)"))return true;
        return false;
    }
    public static string Reason(string word){
        string proposed;
        if(Fix.TryGetValue(word,out proposed))return "疑似错别字，核对是否应写作“"+proposed+"”。";
        if(word=="的之间"||word=="与之间")return "检查是否多写了介词，或遗漏了另一对象。";
        if(word.EndsWith("与"))return "核实“与”是在连接并列对象，还是应使用“于”。";
        if(word=="一项或多项")return "若用于引用多项权利要求，请核实是否明确择一。";
        return null;
    }
}
public partial class Review{
    static readonly Regex Suspicious=new Regex(@"权利要(?!求)|所(?!描|叙|陈|记)[\u4e00-\u9fff]述|[，,。；]的|、及|\d+各(?=[\u4e00-\u9fff])|数量位[一二三四五六七八九十\d]+个|(?<=[，。；：\s]|^)[—-]{1,2}种|设置[^，。；、]{0,3}设置|[\u4e00-\u9fff]\+[\u4e00-\u9fff]|([\u4e00-\u9fff]{2,8})\1",RegexOptions.None,TimeSpan.FromMilliseconds(500));
    void CheckTypos(Para p,string[] ignore){
        foreach(Match m in Suspicious.Matches(p.Full)){
            if(ignore.Contains(m.Value)||Regex.IsMatch(m.Value,@"^(?:所述所述|包括包括|进行进行|根据根据|通过通过|以及以及|所述的所述|所述.{0,1}述)$"))continue;
            if(ignore.Any(s=>s.Contains(m.Value)&&p.Full.IndexOf(s,StringComparison.Ordinal)>=0))continue;
            bool repeated=m.Groups[1].Success;
            if(repeated&&Regex.IsMatch(m.Groups[1].Value,"^(?:控制|处理|存储|检测|显示|连接|获取|输出|输入|执行|接收|驱动|计算|调节|设置|采集|发送|选择|识别|传输|调整|生成|更新|判断|预测|训练|确定)$"))continue;
            string label=repeated?"疑似重复短语":"疑似文字或搭配错误";
            Add(p,3,"文字",m.Value,label+"“"+m.Value+"”","请结合上下文核对，允许保留正常的技术用语。",m.Index);
        }
    }
}
}
