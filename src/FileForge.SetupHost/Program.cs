using System.Text.Json;
using FileForge.Infrastructure.Deployment;

Semaphore? setupGate=null; bool setupAcquired=false;
try
{
    if(args.Length<1)throw new IOException("Expected discover, install or uninstall.");
    var mode=args[0];
    if(mode is "install" or "uninstall"){setupGate=new Semaphore(1,1,@"Local\FileForge.Setup.v0.4");setupAcquired=setupGate.WaitOne(0);if(!setupAcquired)throw new IOException("Another FileForge setup operation is active in this Windows session.");}var options=new Dictionary<string,string>(StringComparer.Ordinal);
    for(var i=1;i<args.Length;i+=2){if(i+1>=args.Length || !args[i].StartsWith("--",StringComparison.Ordinal) || !options.TryAdd(args[i],args[i+1]))throw new IOException("Invalid setup arguments.");}
    string Required(string key)=>options.TryGetValue(key,out var value)?value:throw new IOException("Missing setup argument "+key);
    bool Flag(string key)=>Required(key) switch { "1"=>true,"0"=>false,_=>throw new IOException("Invalid option "+key) };
    var registry=new UserInstallationRegistry(new WindowsUserRegistryStore());
    if(mode=="discover")
    {
        if(options.Keys.Any(x=>x!="--output"))throw new IOException("Unknown discovery option.");
        var installed=registry.Find();
        if(installed is not null)File.WriteAllText(Required("--output"),installed.Location);
        return 0;
    }
    var manager=new InstallationManager(registry,new InstalledProcessProbe(),InstallationEnvironment.CurrentUser());
    SetupResult result;
    if(mode=="install")
    {
        var allowed=new[]{"--payload","--target","--uninstaller","--start-link","--desktop-link","--explorer","--start-menu","--desktop"};
        if(options.Keys.Any(x=>!allowed.Contains(x,StringComparer.Ordinal)))throw new IOException("Unknown installation option.");
        result=manager.Install(new(Required("--payload"),Required("--target"),Required("--uninstaller"),Required("--start-link"),Required("--desktop-link"),new(Flag("--explorer"),Flag("--start-menu"),Flag("--desktop"))));
    }
    else if(mode=="uninstall")
    {
        if(options.Keys.Any(x=>x!="--target"))throw new IOException("Unknown uninstallation option.");
        result=manager.Uninstall(Required("--target"));
    }
    else throw new IOException("Unknown setup operation.");
    Console.WriteLine(result.Warnings.Count==0?"FileForge setup completed.":"Completed with preserved modified files: "+string.Join(" | ",result.Warnings));
    return result.Success?0:1;
}
catch(ApplicationRunningException ex){Console.Error.WriteLine(ex.Message);return 10;}
catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
finally{if(setupAcquired)setupGate!.Release();setupGate?.Dispose();}