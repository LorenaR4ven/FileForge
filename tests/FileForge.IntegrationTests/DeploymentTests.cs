using System.Text.Json;
using FileForge.Infrastructure.Deployment;

namespace FileForge.IntegrationTests;

[CollectionDefinition("Deployment",DisableParallelization=true)] public sealed class DeploymentCollection;
[Collection("Deployment")]
public sealed class DeploymentTests
{
    [Fact] public void InstallReinstallUpgradeAndUninstallPreserveUnknownFilesAndProfile()
    {
        using var f=new Fixture(); var first=f.Package("0.4.0",("obsolete.dll","old component"));
        var report=f.Manager.Install(f.Request(first)); Assert.True(report.Success); Assert.Equal("0.4.0",f.Registry.Find()!.Version);
        Assert.True(File.Exists(f.Environment.StartShortcut)); Assert.False(File.Exists(f.Environment.DesktopShortcut)); Assert.Equal(3,f.Store.Nodes.Count);
        var personal=Path.Combine(f.Target,"personal-note.txt"); File.WriteAllText(personal,"personal synthetic data");
        var config=f.Tree.File("profile/settings.json","synthetic settings");
        Assert.True(f.Manager.Install(f.Request(first)).Success);
        var next=f.Package("0.4.1",("new.dll","new component")); Assert.True(f.Manager.Install(f.Request(next,new(true,true,true))).Success);
        Assert.Equal("0.4.1",f.Manager.ReadInstalled(f.Target)!.Version); Assert.False(File.Exists(Path.Combine(f.Target,"obsolete.dll"))); Assert.True(File.Exists(f.Environment.DesktopShortcut));
        var result=f.Manager.Uninstall(f.Target); Assert.True(result.Success); Assert.Empty(f.Store.Nodes); Assert.True(Directory.Exists(f.Target));
        Assert.Equal("personal synthetic data",File.ReadAllText(personal)); Assert.Equal("synthetic settings",File.ReadAllText(config)); Assert.False(File.Exists(f.Environment.StartShortcut)); Assert.False(File.Exists(f.Environment.DesktopShortcut));
    }
    [Fact] public void PreviewTwoUpgradeRemovesLegacyBackgroundSelectionValueAndUninstallsBothVerbs()
    {
        using var f=new Fixture();Assert.True(f.Manager.Install(f.Request(f.Package("0.4.0"))).Success);
        var old=f.Store.Nodes[ExplorerRegistration.BackgroundKey];var values=old.Values.ToDictionary(x=>x.Key,x=>x.Value);values["MultiSelectModel"]="Single";f.Store.Nodes[ExplorerRegistration.BackgroundKey]=old with{Values=values};
        var next=ExplorerRegistration.Context(f.Target,true);Assert.Equal(new[]{"MultiSelectModel"},ExplorerRegistration.ObsoleteValues(values,next));
        Assert.True(f.Manager.Install(f.Request(f.Package("0.4.0.2"))).Success);Assert.Equal("0.4.0.2",f.Registry.Find()!.Version);Assert.False(f.Store.Nodes[ExplorerRegistration.BackgroundKey].Values.ContainsKey("MultiSelectModel"));Assert.True(f.Manager.Uninstall(f.Target).Success);Assert.Empty(f.Store.Nodes);
    }
    [Fact] public void ApprovedPreviewUpgradesToStableAndUninstallsWithoutRemovingPersonalFiles()
    {
        using var f=new Fixture();Assert.True(f.Manager.Install(f.Request(f.Package("0.4.0.3"))).Success);
        var personal=Path.Combine(f.Target,"personal-note.txt");File.WriteAllText(personal,"preserve me");
        Assert.True(f.Manager.Install(f.Request(f.Package("1.0.0"))).Success);
        Assert.Equal("1.0.0",f.Registry.Find()!.Version);Assert.Equal("preserve me",File.ReadAllText(personal));
        Assert.True(f.Manager.Uninstall(f.Target).Success);Assert.Empty(f.Store.Nodes);Assert.Equal("preserve me",File.ReadAllText(personal));
    }
    [Fact] public void UnexpectedObsoleteRegistryValuesAreRetained()
    {
        var next=ExplorerRegistration.Context(@"C:\Synthetic\FileForge",true);Assert.Throws<IOException>(()=>ExplorerRegistration.ObsoleteValues(new Dictionary<string,object>{{"Foreign","value"}},next));
    }
    [Fact] public void OptionChangesRemoveOnlyPreviouslyOwnedResources()
    {
        using var f=new Fixture();var p=f.Package("0.4.0");f.Manager.Install(f.Request(p,new(true,true,true)));
        f.Manager.Install(f.Request(p,new(false,false,false)));Assert.Single(f.Store.Nodes);Assert.True(f.Store.Nodes.ContainsKey(ExplorerRegistration.UninstallKey));Assert.False(File.Exists(f.Environment.StartShortcut));Assert.False(File.Exists(f.Environment.DesktopShortcut));
        f.Manager.Uninstall(f.Target);Assert.False(Directory.Exists(f.Target));Assert.Empty(f.Store.Nodes);
    }
    [Fact] public void UnknownPreexistingFileIsNeverOverwrittenAndNoRegistryWritten()
    {
        using var f=new Fixture();Directory.CreateDirectory(f.Target);var unknown=Path.Combine(f.Target,ProductIdentity.Executable);File.WriteAllText(unknown,"not owned");
        Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.0"))));Assert.Equal("not owned",File.ReadAllText(unknown));Assert.Empty(f.Store.Nodes);Assert.False(File.Exists(Path.Combine(f.Target,ProductIdentity.ManifestName)));
    }
    [Fact] public void ModifiedOwnedFilesBlockUpgradeAndAreRetainedAtUninstall()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0")));var exe=Path.Combine(f.Target,ProductIdentity.Executable);File.WriteAllText(exe,"user modified bytes");
        Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.1"))));Assert.Equal("user modified bytes",File.ReadAllText(exe));
        var report=f.Manager.Uninstall(f.Target);Assert.Contains(report.Warnings,x=>x.Contains("Modified file retained"));Assert.Equal("user modified bytes",File.ReadAllText(exe));Assert.True(Directory.Exists(f.Target));
    }
    [Fact] public void ModifiedObsoleteComponentIsPreservedDuringUpgradeAndUninstall()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0",("old.dll","old"))));var path=Path.Combine(f.Target,"old.dll");File.WriteAllText(path,"modified obsolete");
        Assert.Contains(f.Manager.Install(f.Request(f.Package("0.4.1"))).Warnings,x=>x.Contains("Modified obsolete"));Assert.Equal("modified obsolete",File.ReadAllText(path));
        f.Manager.Uninstall(f.Target);Assert.Equal("modified obsolete",File.ReadAllText(path));
    }
    [Fact] public void FailureAfterPublishingFilesRollsBackOwnedFilesAndRegistry()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0",("old.dll","old"))));var before=File.ReadAllText(Path.Combine(f.Target,ProductIdentity.Executable));
        f.Store.FailNextWrite=true;
        var error=Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.1",("new.dll","new")))));
        Assert.Contains("rollback",error.Message);Assert.Equal(before,File.ReadAllText(Path.Combine(f.Target,ProductIdentity.Executable)));Assert.True(File.Exists(Path.Combine(f.Target,"old.dll")));Assert.False(File.Exists(Path.Combine(f.Target,"new.dll")));Assert.Equal("0.4.0",f.Registry.Find()!.Version);Assert.Equal("0.4.0",f.Manager.ReadInstalled(f.Target)!.Version);
    }
    [Fact] public void FailedFirstInstallDoesNotLeaveCompletedRegistrationOrOwnedPayload()
    {
        using var f=new Fixture();f.Store.FailNextWrite=true;Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.0"))));Assert.Empty(f.Store.Nodes);Assert.False(File.Exists(Path.Combine(f.Target,ProductIdentity.Executable)));Assert.False(File.Exists(f.Environment.StartShortcut));
    }
    [Fact] public void TamperedPayloadAndTraversalAreRejectedBeforeCreatingTarget()
    {
        using var f=new Fixture();var p=f.Package("0.4.0");File.AppendAllText(Path.Combine(p,ProductIdentity.Executable),"tampered");Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(p)));Assert.False(Directory.Exists(f.Target));
        var manifest=new PayloadManifest(ProductIdentity.Id,"0.4.0",[new("../escape.txt",new string('A',64)),new(ProductIdentity.Executable,new string('A',64))]);File.WriteAllText(Path.Combine(p,ProductIdentity.PayloadName),JsonSerializer.Serialize(manifest));Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(p)));Assert.False(Directory.Exists(f.Target));
    }
    [Fact] public void ForgedOwnershipCannotDeleteFilesOutsideDedicatedInstallOrShortcutPaths()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0")));var personal=f.Tree.File("outside.txt","personal synthetic");var state=f.Manager.ReadInstalled(f.Target)!;
        var forged=state with { Files=state.Files.Concat([new OwnedFile(personal,InstallationPaths.Hash(personal))]).ToArray() };
        File.WriteAllText(Path.Combine(f.Target,ProductIdentity.ManifestName),JsonSerializer.Serialize(forged,ProductIdentity.Json));Assert.Throws<IOException>(()=>f.Manager.Uninstall(f.Target));Assert.Equal("personal synthetic",File.ReadAllText(personal));Assert.True(File.Exists(Path.Combine(f.Target,ProductIdentity.Executable)));
    }
    [Fact] public void DifferentLocationAndDowngradeAreRejected()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.1")));Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.0"))));
        var elsewhere=f.Request(f.Package("0.4.2")) with { Target=Path.Combine(f.Tree.Root,"elsewhere") };Assert.Throws<IOException>(()=>f.Manager.Install(elsewhere));Assert.Equal("0.4.1",f.Registry.Find()!.Version);
    }
    [Fact] public void MissingOwnershipManifestNeverAuthorizesRegisteredOverwriteOrRemoval()
    {
        using var f=new Fixture();var p=f.Package("0.4.0");f.Manager.Install(f.Request(p));File.Delete(Path.Combine(f.Target,ProductIdentity.ManifestName));
        Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(p)));Assert.Throws<IOException>(()=>f.Manager.Uninstall(f.Target));Assert.True(File.Exists(Path.Combine(f.Target,ProductIdentity.Executable)));
    }
    [Fact] public void RunningInstalledAppRequiresClosureWithoutTerminatingIt()
    {
        using var f=new Fixture();f.Probe.Running=true;Assert.Throws<ApplicationRunningException>(()=>f.Manager.Install(f.Request(f.Package("0.4.0"))));Assert.False(Directory.Exists(f.Target));
    }
    [Fact] public void UnsafeRootsRepositoryAndProtectedSystemTreesAreRejected()
    {
        using var f=new Fixture();Assert.Throws<IOException>(()=>f.Manager.ValidateTarget(f.Tree.Root));Assert.Throws<IOException>(()=>f.Manager.ValidateTarget(Path.GetPathRoot(f.Target)!));
        var repo=f.Tree.Folder("repo/.git");Assert.Throws<IOException>(()=>f.Manager.ValidateTarget(Path.Combine(Path.GetDirectoryName(repo)!,"nested")));
        Assert.Throws<IOException>(()=>f.Manager.ValidateTarget(Path.Combine(f.Environment.ForbiddenTrees.Single(),"FileForge")));
    }
    [Fact] public void ForeignRegistryEntriesAreNeverReplacedOrDeleted()
    {
        using var f=new Fixture();f.Store.Nodes[ExplorerRegistration.SelectedFolderKey]=new(new Dictionary<string,object>{[""]="Another application"},new Dictionary<string,RegistryNode>());
        Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.0"))));Assert.Equal("Another application",f.Store.Nodes[ExplorerRegistration.SelectedFolderKey].Values[""]);Assert.False(Directory.Exists(f.Target));
    }
    [Fact] public void UnexpectedValuesOnOwnedRegistryKeysArePreserved()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0")));var old=f.Store.Nodes[ExplorerRegistration.SelectedFolderKey];var values=old.Values.ToDictionary(x=>x.Key,x=>x.Value);values["foreign-setting"]="keep";f.Store.Nodes[ExplorerRegistration.SelectedFolderKey]=old with { Values=values };
        Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.1"))));Assert.Equal("keep",f.Store.Nodes[ExplorerRegistration.SelectedFolderKey].Values["foreign-setting"]);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void StaticCommandsUseOnlyQuotedInstalledExecutableAndCorrectContext(bool background)
    {
        var exe=@"C:\Users\Synthetic\Apps com espaços\Árvore 日本語\FileForge.Desktop.exe";var command=ExplorerRegistration.Command(exe,background);
        Assert.Equal("\""+exe+"\" --source \""+(background?"%V":"%1")+"\\.\"",command);Assert.DoesNotContain("cmd.exe",command,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("powershell",command,StringComparison.OrdinalIgnoreCase);
        Assert.Throws<IOException>(()=>ExplorerRegistration.Command(@"C:\Windows\cmd.exe",background));
    }
    [Fact] public void OnlyFolderContextsAndExclusiveUninstallKeyAreTouched()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0")));Assert.Equal(ExplorerRegistration.Keys.OrderBy(x=>x),f.Store.Nodes.Keys.OrderBy(x=>x));
        Assert.DoesNotContain(f.Store.Nodes.Keys,x=>x.Contains("HKLM",StringComparison.OrdinalIgnoreCase) || x.Contains('*'));
        var app=f.Store.Nodes[ExplorerRegistration.UninstallKey];Assert.False(app.Values.ContainsKey("Publisher"));Assert.Equal("0.4.0",app.Values["DisplayVersion"]);
        Assert.Equal("Single",f.Store.Nodes[ExplorerRegistration.SelectedFolderKey].Values["MultiSelectModel"]);
    }
    [Fact] public void AModifiedDesktopShortcutIsRetainedAndNotDuplicatedOnUpgrade()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0"),new(true,true,true)));File.WriteAllText(f.Environment.DesktopShortcut,"another user target");
        Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.1"),new(true,true,true))));Assert.Equal("another user target",File.ReadAllText(f.Environment.DesktopShortcut));f.Manager.Uninstall(f.Target);Assert.Equal("another user target",File.ReadAllText(f.Environment.DesktopShortcut));
    }
    [Fact] public void UnicodeCustomLocationIsInstalledAndRemovedWithoutTouchingOtherData()
    {
        using var f=new Fixture();var target=Path.Combine(f.Tree.Root,"Árvore 日本語","Apps com espaços","FileForge");var request=f.Request(f.Package("0.4.0")) with { Target=target };
        Assert.True(f.Manager.Install(request).Success);Assert.Equal(target,f.Registry.Find()!.Location);Assert.True(File.Exists(Path.Combine(target,ProductIdentity.Executable)));
        f.Manager.Uninstall(target);Assert.False(Directory.Exists(target));Assert.Empty(f.Store.Nodes);
    }
    [Theory] [InlineData("CON")] [InlineData("AUX.txt")] [InlineData("trailing.")]
    public void InvalidInstallationComponentsAreRejected(string name)
    {using var f=new Fixture();Assert.Throws<IOException>(()=>f.Manager.ValidateTarget(Path.Combine(f.Tree.Root,name)));}
    [Fact] public void RealSharingFailureDuringUpgradeAndUninstallIsNeverReportedAsSuccess()
    {
        using var f=new Fixture();f.Manager.Install(f.Request(f.Package("0.4.0")));var exe=Path.Combine(f.Target,ProductIdentity.Executable);var before=File.ReadAllText(exe);
        using(var locked=new FileStream(exe,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            Assert.Throws<IOException>(()=>f.Manager.Install(f.Request(f.Package("0.4.1"))));
            Assert.Throws<IOException>(()=>f.Manager.Uninstall(f.Target));
            Assert.Equal("0.4.0",f.Registry.Find()!.Version);Assert.Equal(before,File.ReadAllText(exe));
        }
        Assert.True(f.Manager.Uninstall(f.Target).Success);
    }
    [Fact] public void PreexistingPersonalFilesInCustomDirectoryRemainByteIdentical()
    {
        using var f=new Fixture();Directory.CreateDirectory(f.Target);var path=Path.Combine(f.Target,"notes.txt");File.WriteAllText(path,"preexisting synthetic data");var before=InstallationPaths.Hash(path);
        f.Manager.Install(f.Request(f.Package("0.4.0")));f.Manager.Uninstall(f.Target);Assert.Equal(before,InstallationPaths.Hash(path));Assert.True(Directory.Exists(f.Target));
    }
    private sealed class Fixture : IDisposable
    {
        public TemporaryTree Tree { get; }=new();public Store Store { get; }=new();public Probe Probe { get; }=new();
        public InstallationEnvironment Environment { get; } public UserInstallationRegistry Registry { get; } public InstallationManager Manager { get; } public string Target { get; }
        private readonly string uninstaller,start,desktop;
        public Fixture()
        {
            var profile=Tree.Folder("profile");var programs=Tree.Folder("profile/Programs");var desktopDir=Tree.Folder("profile/Desktop");var forbidden=Tree.Folder("system");
            Environment=new(Path.Combine(programs,"FileForge/FileForge.lnk"),Path.Combine(desktopDir,"FileForge.lnk"),[profile,programs,desktopDir],[forbidden]);Registry=new(Store);Manager=new(Registry,Probe,Environment);Target=Path.Combine(Tree.Root,"apps/FileForge");
            uninstaller=Tree.File("templates/uninstall.exe","synthetic uninstaller bytes");start=Tree.File("templates/start.lnk","synthetic start shortcut");desktop=Tree.File("templates/desktop.lnk","synthetic desktop shortcut");
        }
        public string Package(string version,params (string Name,string Content)[] extra)
        {
            var name="payload-"+Guid.NewGuid().ToString("N");var root=Tree.Folder(name);Tree.File(name+"/"+ProductIdentity.Executable,"synthetic app "+version);
            foreach(var file in extra)Tree.File(name+"/"+file.Name,file.Content);
            var files=Directory.GetFiles(root,"*",SearchOption.AllDirectories).Select(x=>new PayloadFile(Path.GetRelativePath(root,x),InstallationPaths.Hash(x))).ToArray();File.WriteAllText(Path.Combine(root,ProductIdentity.PayloadName),JsonSerializer.Serialize(new PayloadManifest(ProductIdentity.Id,version,files),ProductIdentity.Json));return root;
        }
        public InstallRequest Request(string payload,InstallOptions? options=null)=>new(payload,Target,uninstaller,start,desktop,options??new());
        public void Dispose()=>Tree.Dispose();
    }
    private sealed class Probe : IInstalledProcessProbe { public bool Running; public bool IsRunning(string executable)=>Running; }
    private sealed class Store : IUserRegistryStore
    {
        public Dictionary<string,RegistryNode> Nodes { get; }=new(StringComparer.OrdinalIgnoreCase);public bool FailNextWrite;
        public RegistryNode? Read(string key)=>Nodes.GetValueOrDefault(key);
        public void Write(string key,RegistryNode node){if(FailNextWrite){FailNextWrite=false;throw new IOException("Synthetic Registry write failure");}Nodes[key]=node;}
        public void Delete(string key)=>Nodes.Remove(key);
    }
}