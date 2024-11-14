using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

public class GClass563
{
    private static bool smethod_0<T>(
        GClass563.Class404<T> group1,
        GClass563.Class404<T> group2,
        float targetDistance,
        float period
    )
    {
        float leftMost1 = group1.LeftMost;
        float rightMost1 = group1.RightMost;
        float leftMost2 = group2.LeftMost;
        float rightMost2 = group2.RightMost;
        float num = group2.Average - group1.Average;
        if ((double)Math.Abs(num) >= (double)period * 0.5)
        {
            if ((double)num > 0.0)
            {
                leftMost1 += period;
                rightMost1 += period;
            }
            else
            {
                leftMost2 += period;
                rightMost2 += period;
            }
        }
        return (double)leftMost1 >= (double)leftMost2
            ? (double)leftMost1 < (double)rightMost2 + (double)targetDistance
            : (double)rightMost1 + (double)targetDistance > (double)leftMost2;
    }

    public static void SpaceOut<T>(
        List<KeyValuePair<float, T>> items,
        float targetDistance,
        float period
    )
    {
        GClass563.Class405<T> class405 = new GClass563.Class405<T>();
        class405.items = items;
        class405.targetDistance = targetDistance;
        List<GClass563.Class404<T>> list = class405
            .items.Select<KeyValuePair<float, T>, GClass563.Class404<T>>(
                new Func<KeyValuePair<float, T>, int, GClass563.Class404<T>>(class405.method_0)
            )
            .ToList<GClass563.Class404<T>>();
        bool flag;
        do
        {
            flag = false;
            foreach (GClass563.Class404<T> class404 in list)
                class404.SpaceOut();
            if (list.Count > 1)
            {
                GClass563.Class404<T> group1 = list[0];
                for (int index1 = 1; index1 <= list.Count && list.Count > 1; ++index1)
                {
                    int index2 = index1 < list.Count ? index1 : 0;
                    GClass563.Class404<T> class404 = list[index2];
                    if (GClass563.smethod_0<T>(group1, class404, class405.targetDistance, period))
                    {
                        flag = true;
                        group1.Merge(class404, period);
                        list.RemoveAt(index2);
                        --index1;
                    }
                    else
                        group1 = class404;
                }
            }
        } while (flag && list.Count > 1);
        foreach (GClass563.Class404<T> class404 in list)
            class404.ApplySpacing();
    }

    private class Class404<T>
    {
        public float Average;
        private float float_0;
        private readonly List<KeyValuePair<float, T>> list_0;
        private readonly float float_1;
        public List<int> Items;

        public float LeftMost
        {
            get { return this.Average - this.float_0; }
        }

        public float RightMost
        {
            get { return this.Average + this.float_0; }
        }

        public Class404(List<KeyValuePair<float, T>> values, float targetDistance)
        {
            this.Items = new List<int>();
            this.list_0 = values;
            this.float_1 = targetDistance;
        }

        public void SpaceOut()
        {
            if (this.Items.Count < 1)
                return;
            this.Average = this.Items.Average<int>(new Func<int, float>(method_0));
            this.float_0 = (float)((double)(this.Items.Count - 1) * (double)this.float_1 * 0.5);
        }

        public void Merge(GClass563.Class404<T> group, float period)
        {
            float num1 =
                this.Average * (float)this.Items.Count
                + group.Items.Sum<int>(new Func<int, float>(method_1));
            float num2 = group.Average - this.Average;
            if ((double)Math.Abs(num2) >= (double)period * 0.5)
            {
                if ((double)num2 > 0.0)
                {
                    num1 -= (float)group.Items.Count * period;
                    foreach (int index in group.Items)
                    {
                        KeyValuePair<float, T> keyValuePair = this.list_0[index];
                        keyValuePair = new KeyValuePair<float, T>(
                            keyValuePair.Key - period,
                            keyValuePair.Value
                        );
                        this.list_0[index] = keyValuePair;
                    }
                }
                else
                {
                    num1 += (float)group.Items.Count * period;
                    foreach (int index in group.Items)
                    {
                        KeyValuePair<float, T> keyValuePair = this.list_0[index];
                        keyValuePair = new KeyValuePair<float, T>(
                            keyValuePair.Key + period,
                            keyValuePair.Value
                        );
                        this.list_0[index] = keyValuePair;
                    }
                }
            }
            this.Items.AddRange((IEnumerable<int>)group.Items);
            this.Average = num1 / (float)this.Items.Count;
            this.float_0 = (float)((double)(this.Items.Count - 1) * (double)this.float_1 * 0.5);
        }

        public void ApplySpacing()
        {
            float leftMost = this.LeftMost;
            this.Items.Sort(new Comparison<int>(method_2));
            foreach (int index in this.Items)
            {
                this.list_0[index] = new KeyValuePair<float, T>(leftMost, this.list_0[index].Value);
                leftMost += this.float_1;
            }
        }

        [CompilerGenerated]
        private float method_0(int index)
        {
            return this.list_0[index].Key;
        }

        [CompilerGenerated]
        private float method_1(int index)
        {
            return this.list_0[index].Key;
        }

        [CompilerGenerated]
        private int method_2(int l, int r)
        {
            return this.list_0[l].Key.CompareTo(this.list_0[r].Key);
        }
    }

    [CompilerGenerated]
    private sealed class Class405<T>
    {
        public List<KeyValuePair<float, T>> items;
        public float targetDistance;

        internal GClass563.Class404<T> method_0(KeyValuePair<float, T> item, int i)
        {
            GClass563.Class404<T> class404 = new GClass563.Class404<T>(
                this.items,
                this.targetDistance
            );
            List<int> intList = new List<int>();
            intList.Add(i);
            class404.Items = intList;
            return class404;
        }
    }
}
