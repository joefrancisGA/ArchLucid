using System.Reflection;

bool failed = false;

foreach (string assembly in args)
{
    try
    {
        Assembly loaded = Assembly.Load(new AssemblyName(assembly));
        Console.WriteLine($"Runtime dependency loaded: {loaded.GetName().FullName}");
    }
    catch (Exception ex) when (ex is FileNotFoundException or FileLoadException or BadImageFormatException or ArgumentException)
    {
        Console.Error.WriteLine($"Scoped test setup error: cannot load '{assembly}': {ex.Message}");
        failed = true;
    }
}

return failed ? 1 : 0;
