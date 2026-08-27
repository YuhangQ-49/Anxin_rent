using AnXinRent.Domain;
namespace AnXinRent.Tests;
public sealed class ChineseMoneyFormatterTests
{
 [Theory][InlineData(0,"人民币零元整")][InlineData(350000,"人民币叁仟伍佰元整")][InlineData(100101,"人民币壹仟零壹元零壹分")][InlineData(120,"人民币壹元贰角")]
 public void Format_UsesChineseFinancialNumerals(long cents,string expected)=>Assert.Equal(expected,ChineseMoneyFormatter.Format(cents));
}
