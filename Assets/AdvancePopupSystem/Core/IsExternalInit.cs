// Polyfill for C# 9 `init` accessors on Unity's .NET Standard 2.1 profile,
// which does not ship System.Runtime.CompilerServices.IsExternalInit.
// The compiler emits a reference to this type when any `init` setter is used.

#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#endif
