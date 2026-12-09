using FileForge.Desktop.Services;
using FileForge.Desktop.ViewModels;
using FileForge.Infrastructure.Deployment;

namespace FileForge.Desktop.Tests;

public sealed class StartupTests
{
    [Fact] public async Task NoArgumentsPreserveReadyStartupAndDoNotRunEngine()
    {
        var engine=new StubEngine();var main=Data.CreateMain(engine);var before=main.Configuration.SourcePath;await main.ApplyStartupAsync(StartupArguments.Parse([]));Assert.Equal(before,main.Configuration.SourcePath);Assert.Null(main.ExecutedRequest);Assert.Equal(0,engine.Calls);
    }
    [Theory] [InlineData(@"C:\Synthetic folder\products")] [InlineData(@"D:\Árvore 日本語\Peças")] [InlineData(@"\\server\share with spaces\pasta")] [InlineData(@"G:\Synced folder")]
    public async Task SourcePathsArePrefilledAndRemainEditableWithoutAutomaticSearch(string path)
    {
        var request=StartupArguments.Parse(["--source",path]);Assert.Null(request.Error);var engine=new StubEngine();var main=Data.CreateMain(engine);await main.ApplyStartupAsync(request);
        Assert.Equal(Path.GetFullPath(path),main.Configuration.SourcePath);Assert.Equal(0,engine.Calls);Assert.Null(main.ExecutedRequest);main.Configuration.SourcePath=@"C:\Another location";Assert.Equal(@"C:\Another location",main.Configuration.SourcePath);
    }
    [Theory] [InlineData("--unknown","whoami")] [InlineData("--source","")] [InlineData("--source","relative/path")] [InlineData("--source","C:\\bad\"quote")]
    public async Task InvalidArgumentsShowMessageAndNeverExecuteCommands(string flag,string value)
    {
        var request=StartupArguments.Parse([flag,value]);Assert.NotNull(request.Error);var engine=new StubEngine();var main=Data.CreateMain(engine);await main.ApplyStartupAsync(request);Assert.True(main.HasMessage);Assert.Equal(0,engine.Calls);Assert.Null(main.ExecutedRequest);
    }
    [Fact] public void WrongArgumentCountsAreRejected()
    {
        Assert.NotNull(StartupArguments.Parse(["--source"]).Error);Assert.NotNull(StartupArguments.Parse(["--source",@"C:\Synthetic","--anything"]).Error);
    }
    [Fact] public async Task MissingSourceKeepsApplicationUsableAndDoesNotCrashOrSearch()
    {
        var root=Path.Combine(Path.GetTempPath(),"FileForge-missing-"+Guid.NewGuid().ToString("N"));var engine=new StubEngine();var main=new MainViewModel(engine,new ImmediateDispatcher(),new SourceValidator(),new TestActions());
        await main.ApplyStartupAsync(StartupArguments.Parse(["--source",root]));Assert.Equal(root,main.Configuration.SourcePath);Assert.True(main.HasMessage);Assert.True(main.IsIdle);Assert.Equal(0,engine.Calls);Assert.Null(main.ExecutedRequest);
    }
    [Theory] [InlineData(@"C:\")] [InlineData(@"C:\Products com espaços\Árvore 日本語")] [InlineData(@"\\server\share with spaces\Folder & tools")]
    public void NativeWindowsArgumentSplittingPreservesExplorerSource(string folder)
    {
        foreach(var background in new[]{false,true})
        {
            var command=ExplorerRegistration.Command(@"C:\Apps with spaces\FileForge\FileForge.Desktop.exe",background).Replace(background?"%V":"%1",folder,StringComparison.Ordinal);
            var arguments=CommandLineToArgvW(command,out var count);Assert.NotEqual(IntPtr.Zero,arguments);
            try
            {
                Assert.Equal(3,count);var flag=System.Runtime.InteropServices.Marshal.PtrToStringUni(System.Runtime.InteropServices.Marshal.ReadIntPtr(arguments,IntPtr.Size));
                var source=System.Runtime.InteropServices.Marshal.PtrToStringUni(System.Runtime.InteropServices.Marshal.ReadIntPtr(arguments,2*IntPtr.Size));
                Assert.Equal("--source",flag);var parsed=StartupArguments.Parse([flag!,source!]);Assert.Null(parsed.Error);Assert.Equal(Path.GetFullPath(folder),parsed.Source);
            }
            finally{_ = LocalFree(arguments);}
        }
    }
    [Fact] public async Task DelayedStartupValidationCannotOverwriteAnExplicitSearchResult()
    {
        var validator=new DelayedFirstValidation();var engine=new StubEngine();var main=new MainViewModel(engine,new ImmediateDispatcher(),validator,new TestActions());main.Configuration.SingleText="001";
        var startup=main.ApplyStartupAsync(StartupArguments.Parse(["--source",Data.Root]));await main.SearchAsync();validator.Complete.SetResult("Late source error");await startup;
        Assert.Equal(1,engine.Calls);Assert.NotNull(main.ExecutedRequest);Assert.Equal("",main.Message);
    }
    private sealed class DelayedFirstValidation : ISourceValidator
    {
        public TaskCompletionSource<string?> Complete { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);private int calls;
        public Task<string?> ValidateAsync(string path,CancellationToken cancellationToken)=>Interlocked.Increment(ref calls)==1?Complete.Task:Task.FromResult<string?>(null);
    }
    [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)] private static extern IntPtr CommandLineToArgvW(string command,out int count);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr pointer);
    [Theory] [InlineData(false)] [InlineData(true)]
    public void ExplorerCommandsNormalizeDriveRootsWithoutQuoteEscapes(bool background)
    {
        var command=ExplorerRegistration.Command(@"C:\Apps\FileForge\FileForge.Desktop.exe",background);Assert.EndsWith(background?"\"%V\\.\"":"\"%1\\.\"",command);
        var parsed=StartupArguments.Parse(["--source",@"C:\\."]);Assert.Null(parsed.Error);Assert.Equal(@"C:\",parsed.Source);
    }
}