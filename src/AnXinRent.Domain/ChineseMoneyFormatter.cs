namespace AnXinRent.Domain;

public static class ChineseMoneyFormatter
{
    private static readonly string[] Digits=["零","壹","贰","叁","肆","伍","陆","柒","捌","玖"];
    private static readonly string[] Units=["","拾","佰","仟"];
    private static readonly string[] Sections=["","万","亿","兆"];
    public static string Format(long cents)
    {
        if(cents<0)throw new ArgumentOutOfRangeException(nameof(cents));var yuan=cents/100;var fraction=(int)(cents%100);var integer=yuan==0?"零":Integer(yuan);var result=$"人民币{integer}元";if(fraction==0)return result+"整";if(fraction/10>0)result+=Digits[fraction/10]+"角";if(fraction%10>0){if(fraction/10==0)result+="零";result+=Digits[fraction%10]+"分";}return result;
    }
    private static string Integer(long value){var parts=new List<string>();var sectionIndex=0;var needZero=false;while(value>0){var section=(int)(value%10000);if(section==0)needZero=parts.Count>0;else{var text=Section(section);if(needZero||section<1000&&parts.Count>0)text+="零";parts.Add(text+Sections[sectionIndex]);needZero=false;}value/=10000;sectionIndex++;}parts.Reverse();return string.Concat(parts);}
    private static string Section(int value){var result="";var zero=false;for(var unit=0;value>0;unit++){var digit=value%10;if(digit==0)zero=result.Length>0;else{if(zero){result=Digits[0]+result;zero=false;}result=Digits[digit]+Units[unit]+result;}value/=10;}return result;}
}
