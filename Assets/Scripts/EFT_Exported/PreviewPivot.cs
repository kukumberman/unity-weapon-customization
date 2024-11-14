using System;
using EFT.UI.WeaponModding;
using UnityEngine;

public class PreviewPivot : MonoBehaviour
{
    public Vector3 pivotPosition = Vector3.zero;

    public Quaternion pivotRotation = Quaternion.identity;

    public Vector3 scale = Vector3.one;

    public Vector3 SpawnPosition = Vector3.zero;

    public PreviewPivot.IconSettings Icon = new PreviewPivot.IconSettings();

    public void AutoAdjustPivot()
    {
        this.pivotPosition = WeaponPreview.GetBounds(base.gameObject).center;
    }

    public PreviewPivot() { }

    [Serializable]
    public class IconSettings
    {
        public Vector3 position;

        public Quaternion rotation;

        public float boundsScale = 1f;

        public float perspective = 15f;

        public bool orthographic;

        public float orthographicSize = 10f;

        public IconSettings() { }
    }
}
