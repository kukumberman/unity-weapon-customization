using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EFT.UI.WeaponModding
{
    public class WeaponPreview : MonoBehaviour
    {
        private Transform Rotator = null;
        private Transform transform_0 = null;
        private Transform transform_1 = null;
        private Transform transform_2 = null;

        private float float_0;
        private float float_1;

        public float Pitch
        {
            get => float_1;
            set
            {
                float_0 = value;
                SyncRotation();
            }
        }

        public float Yaw
        {
            get => float_0;
            set
            {
                float_0 = value;
                SyncRotation();
            }
        }

        [ContextMenu(nameof(ResetPitchAndYaw))]
        public void ResetPitchAndYaw()
        {
            float_1 = 0f;
            float_0 = 0f;
            SyncRotation();
        }

        private void SyncRotation()
        {
            if (this.Rotator == null)
            {
                return;
            }

            this.Rotator.localRotation = Quaternion.Euler(this.float_1, this.float_0, 0f);
        }

        private void Init()
        {
            if (this.transform_0 == null)
            {
                this.method_1();
            }
            if (this.Rotator == null)
            {
                this.method_0();
            }
        }

        private void method_0()
        {
            this.Rotator = new GameObject("Rotator").transform;
            this.Rotator.SetParent(this.transform_0);
            this.Rotator.ResetTransform();
        }

        private void method_1()
        {
            this.transform_0 = new GameObject("Rotator parent").transform;
            this.transform_0.SetParent(null, false);
            this.transform_0.ResetTransform();
            this.transform_0.position = new Vector3(0f, base.transform.localPosition.y, 0f);
        }

        public void method_5(GameObject itemGameObject, Vector3? initialRotation = null)
        {
            Init();

            itemGameObject.transform.ResetTransform();
            if (this.transform_2 == null)
            {
                this.transform_2 = new GameObject("Preview Pivot").transform;
            }
            if (this.transform_1 == null)
            {
                this.transform_1 = new GameObject("Positioned Object").transform;

                // Dima
                this.transform_1.SetParent(this.Rotator, false);
            }
            PreviewPivot component = itemGameObject.GetComponent<PreviewPivot>();
            if (component != null)
            {
                itemGameObject.transform.localPosition = -component.pivotPosition;
                this.transform_2.localRotation = (
                    (initialRotation == null)
                        ? component.Icon.rotation
                        : Quaternion.Euler(initialRotation.Value)
                );
            }
            else
            {
                this.transform_2.localPosition = WeaponPreview.GetBounds(itemGameObject).center;
            }
            ModPlacer component2 = itemGameObject.GetComponent<ModPlacer>();
            if (component2 != null)
            {
                component2.enabled = false;
            }
            itemGameObject.transform.SetParent(this.transform_2, false);
            Animator[] componentsInChildren = this.transform_2.GetComponentsInChildren<Animator>(
                true
            );
            for (int i = 0; i < componentsInChildren.Length; i++)
            {
                componentsInChildren[i].enabled = false;
            }
            this.transform_2.SetParent(this.transform_1.transform, false);
            this.transform_2.localScale = ((component != null) ? component.scale : Vector3.one);
        }

        public void Rotate(float angle, float tilt = 0f, float minTilt = -30f, float maxTilt = 30f)
        {
            if (this.Rotator == null)
            {
                return;
            }
            this.float_0 -= angle * 0.3f;
            if (this.float_0 >= 360f)
            {
                this.float_0 -= 360f;
            }
            else if (this.float_0 < -360f)
            {
                this.float_0 += 360f;
            }
            int num = (Mathf.Cos(0.017453292f * this.float_0) >= 0f) ? 1 : -1;
            this.float_1 += tilt * 0.3f * (float)num;
            if (Math.Abs(minTilt) > Mathf.Epsilon && Math.Abs(maxTilt) > Mathf.Epsilon)
            {
                this.float_1 = Mathf.Clamp(this.float_1, minTilt, maxTilt);
            }
            this.Rotator.localRotation = Quaternion.Euler(this.float_1, this.float_0, 0f);
        }

        public static Bounds GetBounds(GameObject itemGameObject)
        {
            IEnumerable<Bounds> enumerable = itemGameObject
                .GetComponentsInChildren<Renderer>(false)
                .Where(new Func<Renderer, bool>(WeaponPreview.Class2260.class2260_0.method_1))
                .Select(new Func<Renderer, Bounds>(WeaponPreview.Class2260.class2260_0.method_2))
                .Where(new Func<Bounds, bool>(WeaponPreview.Class2260.class2260_0.method_3));
            Bounds[] source = (enumerable as Bounds[]) ?? enumerable.ToArray<Bounds>();
            if (!source.Any<Bounds>())
            {
                return default(Bounds);
            }
            return source.Aggregate(
                new Func<Bounds, Bounds, Bounds>(WeaponPreview.Class2260.class2260_0.method_4)
            );
        }

        private sealed class Class2260
        {
            public static readonly WeaponPreview.Class2260 class2260_0 =
                new WeaponPreview.Class2260();

            //public static Func<LightComponent, bool> func_0;

            public static Func<Renderer, bool> func_1;

            public static Func<Renderer, Bounds> func_2;

            public static Func<Bounds, bool> func_3;

            public static Func<Bounds, Bounds, Bounds> func_4;

            // Note: this type is marked as 'beforefieldinit'.
            static Class2260() { }

            public Class2260() { }

            //internal bool method_0(LightComponent x)
            //{
            //    return !x.IsActive;
            //}

            internal bool method_1(Renderer x)
            {
                return !x.name.Contains("linza") && x.name != "MuzzleJetCombinedMesh";
            }

            internal Bounds method_2(Renderer r)
            {
                return r.bounds;
            }

            internal bool method_3(Bounds b)
            {
                return b.extents != Vector3.zero;
            }

            internal Bounds method_4(Bounds current, Bounds next)
            {
                current.Encapsulate(next);
                return current;
            }
        }
    }
}
