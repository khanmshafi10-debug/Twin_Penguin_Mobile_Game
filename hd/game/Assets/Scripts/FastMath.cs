using System;
namespace Unity.IL2CPP.CompilerServices
{
    /// <summary>Unity's phone compiler looks for this name. It leaves the safety checks out of a class; used only where all sizes are fixed, never for things that come from the internet.</summary>
    public enum Option { NullChecks = 1, ArrayBoundsChecks = 2, DivideByZeroChecks = 3 }
    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Struct | AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
    public class Il2CppSetOptionAttribute : Attribute { public Option Option { get; private set; } public object Value { get; private set; } public Il2CppSetOptionAttribute(Option option, object value) { Option = option; Value = value; } }
}
