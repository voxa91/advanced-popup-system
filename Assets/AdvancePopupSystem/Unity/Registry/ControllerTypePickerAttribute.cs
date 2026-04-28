using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Marks a serialized <c>string</c> field as the assembly-qualified name of an
    /// <see cref="IPopupController"/> implementation. The editor renders it as a type-picker
    /// dropdown rather than a free-form text box, eliminating the rename-breaks-runtime
    /// footgun in <see cref="PopupRegistryAsset"/>.
    /// </summary>
    public sealed class ControllerTypePickerAttribute : PropertyAttribute { }
}
