using System.Runtime.CompilerServices;

namespace CodeChops.Idioma;

/// <summary>
/// Runs the module initializer of a type's assembly, which registers that assembly's texts. An assembly that's only read
/// through reflection, such as a plugin's, hasn't run its own.
/// </summary>
internal static class ModuleInitializers
{
    /// <summary>
    /// Runs the module initializer of the type's assembly, unless it ran before. It does nothing under NativeAOT, which
    /// runs every module initializer as the app starts.
    /// </summary>
    public static void Run(Type type)
    {
        Debug.Assert(type is not null);

        if (!RuntimeFeature.IsDynamicCodeSupported)
            return;

        // A module initializer may throw, and a type that isn't of the runtime has no module to run. The lookup then
        // finds the texts registered so far, and the exception reaches the assembly's own code when that first runs.
        try
        {
            RuntimeHelpers.RunModuleConstructor(type.Module.ModuleHandle);
        }
        catch (Exception)
        {
            // Looked up without the texts of this assembly.
        }
    }
}
