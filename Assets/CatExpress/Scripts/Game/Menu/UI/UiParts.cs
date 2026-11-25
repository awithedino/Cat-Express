using System;
using UnityEngine;

namespace SandDrop
{
    /// <summary>Checks the serialized parts of non-popup UI components; an empty field throws and names itself.</summary>
    public static class UiParts
    {
        public static T Need<T>(T part, Component owner, string fieldName) where T : UnityEngine.Object
        {
            if (part == null) throw new InvalidOperationException(owner.name + " (" + owner.GetType().Name + "): the field '" + fieldName + "' is empty. Drag the part into the component on the prefab root.");
            return part;
        }
    }
}
