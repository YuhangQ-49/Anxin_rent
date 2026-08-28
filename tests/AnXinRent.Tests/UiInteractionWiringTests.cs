using System.Xml.Linq;

namespace AnXinRent.Tests;

public sealed class UiInteractionWiringTests
{
    [Fact]
    public void LauncherBatch_RemainsAsciiOnly_ForLegacyWindowsCommandCodePages()
    {
        var repositoryRoot = FindRepositoryRoot();
        var bytes = File.ReadAllBytes(Path.Combine(repositoryRoot, "打开安心收租.cmd"));
        Assert.DoesNotContain(bytes, value => value > 0x7F);
    }

    [Fact]
    public void MainWindow_AllVisibleButtonsAreWiredToAnAction()
    {
        var repositoryRoot = FindRepositoryRoot();
        var xamlFiles = Directory.GetFiles(
            Path.Combine(repositoryRoot, "src", "AnXinRent.App"),
            "*.xaml",
            SearchOption.AllDirectories);

        var unwiredButtons = xamlFiles
            .SelectMany(file => XDocument.Load(file).Descendants())
            .Where(element => element.Name.LocalName == "Button")
            .Where(element => element.Attribute("Command") is null && element.Attribute("Click") is null)
            .Select(element => element.Attribute("Content")?.Value ?? "<无文字按钮>")
            .ToArray();

        Assert.True(
            unwiredButtons.Length == 0,
            $"以下按钮没有绑定操作：{string.Join("、", unwiredButtons)}");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AnXinRent.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("找不到安心收租项目根目录。");
    }
}
