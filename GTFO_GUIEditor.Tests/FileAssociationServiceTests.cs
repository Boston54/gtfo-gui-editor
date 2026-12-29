using System;
using System.IO;
using GTFO_GUIEditor.Services;
using Microsoft.Win32;
using Xunit;

namespace GTFO_GUIEditor.Tests;

public sealed class FileAssociationServiceTests : IDisposable
{
    private readonly string _registryPath = $@"Software\Classes\GTFO_GUIEditor_Tests_{Guid.NewGuid():N}";
    private readonly string _executablePath = Path.Combine(Path.GetTempPath(), "GTFO_GUIEditor.exe");

    [Fact]
    public void RegisterCreatesRundownAssociationAndCanBeRepeated()
    {
        using RegistryKey classesRoot = Registry.CurrentUser.CreateSubKey(_registryPath)!;

        FileAssociationService.Register(classesRoot, _executablePath);
        FileAssociationService.Register(classesRoot, _executablePath);

        using RegistryKey? extension = classesRoot.OpenSubKey(".rundown");
        Assert.Equal(FileAssociationService.ProgId, extension?.GetValue(null));
        Assert.Equal(string.Empty, extension?.OpenSubKey("OpenWithProgids")?.GetValue(FileAssociationService.ProgId));
        using RegistryKey? progId = classesRoot.OpenSubKey(FileAssociationService.ProgId);
        Assert.Equal("GTFO Level Editor Rundown Project", progId?.GetValue("FriendlyTypeName"));
        Assert.Equal($"\"{Path.GetFullPath(_executablePath)}\",0", progId?.OpenSubKey("DefaultIcon")?.GetValue(null));
        Assert.Equal($"\"{Path.GetFullPath(_executablePath)}\" \"%1\"", progId?.OpenSubKey(@"shell\open\command")?.GetValue(null));
        using RegistryKey? application = classesRoot.OpenSubKey(@"Applications\GTFO_GUIEditor.exe");
        Assert.Equal("GTFO Level Editor", application?.GetValue("FriendlyAppName"));
        Assert.Equal(string.Empty, application?.OpenSubKey("SupportedTypes")?.GetValue(".rundown"));
    }

    [Fact]
    public void RegisterPreservesAnExistingForeignDefault()
    {
        using RegistryKey classesRoot = Registry.CurrentUser.CreateSubKey(_registryPath)!;
        using (RegistryKey extension = classesRoot.CreateSubKey(".rundown")!)
        {
            extension.SetValue(null, "OtherEditor.Rundown", RegistryValueKind.String);
        }

        FileAssociationService.Register(classesRoot, _executablePath);

        using RegistryKey? registeredExtension = classesRoot.OpenSubKey(".rundown");
        Assert.Equal("OtherEditor.Rundown", registeredExtension?.GetValue(null));
        Assert.Equal(string.Empty, registeredExtension?.OpenSubKey("OpenWithProgids")?.GetValue(FileAssociationService.ProgId));
    }

    [Fact]
    public void UnregisterRemovesOnlyThisApplicationsEntries()
    {
        using RegistryKey classesRoot = Registry.CurrentUser.CreateSubKey(_registryPath)!;
        FileAssociationService.Register(classesRoot, _executablePath);
        using (RegistryKey extension = classesRoot.OpenSubKey(".rundown", writable: true)!)
        {
            using RegistryKey openWithKey = extension.CreateSubKey("OpenWithProgids")!;
            openWithKey.SetValue("Foreign.Editor", string.Empty, RegistryValueKind.String);
        }

        FileAssociationService.Unregister(classesRoot, _executablePath);

        using RegistryKey? extensionAfterUninstall = classesRoot.OpenSubKey(".rundown");
        Assert.NotNull(extensionAfterUninstall);
        Assert.Null(extensionAfterUninstall!.GetValue(null));
        Assert.Equal(string.Empty, extensionAfterUninstall.OpenSubKey("OpenWithProgids")?.GetValue("Foreign.Editor"));
        Assert.Null(extensionAfterUninstall.OpenSubKey("OpenWithProgids")?.GetValue(FileAssociationService.ProgId));
        Assert.Null(classesRoot.OpenSubKey(FileAssociationService.ProgId));
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_registryPath, throwOnMissingSubKey: false);
    }
}