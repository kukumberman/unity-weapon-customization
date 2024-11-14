using System;
using System.Collections.Generic;

public class GClass368
{
    private List<GClass368.GStruct15> list_0 = new List<GClass368.GStruct15>(20);

    public float LengthFromAngle(double widthHalf, double heightHalf, float angle)
    {
        if ((double)angle < 0.0)
            angle += 360f;
        else if ((double)angle > 360.0)
            angle -= 360f;
        GClass368.GStruct15 gstruct15 = this.method_0(widthHalf, heightHalf);
        int angle1 = (int)Math.Floor((double)angle);
        double cashLength = gstruct15.GetCashLength(angle1);
        double angle2 = 0.01745329 * (double)angle;
        double startAngle = 0.01745329 * (double)angle1;
        double curveLength = gstruct15.GetCurveLength(startAngle, angle2);
        return (float)(cashLength + curveLength);
    }

    public float AngleFromLength(float widthHalf, float heightHalf, float length)
    {
        GClass368.GStruct15 gstruct15 = this.method_0((double)widthHalf, (double)heightHalf);
        if ((double)length < 0.0)
            length += (float)gstruct15.Length;
        else if ((double)length > gstruct15.Length)
            length -= (float)gstruct15.Length;
        return gstruct15.GetAngle(length);
    }

    public float GetLength(double widthHalf, double heightHalf)
    {
        return (float)this.method_0(widthHalf, heightHalf).Length;
    }

    private GClass368.GStruct15 method_0(double widthHalf, double heightHalf)
    {
        GClass368.GStruct15 gstruct15 = new GClass368.GStruct15();
        bool flag = false;
        for (int index = 0; index < this.list_0.Count; ++index)
        {
            if (
                (int)this.list_0[index].Width == (int)widthHalf
                && (int)this.list_0[index].Height == (int)heightHalf
            )
            {
                gstruct15 = this.list_0[index];
                flag = true;
                break;
            }
        }
        if (!flag)
        {
            gstruct15 = new GClass368.GStruct15(widthHalf, heightHalf, 40);
            gstruct15.CalculateLengthCash();
            this.list_0.Add(gstruct15);
        }
        return gstruct15;
    }

    public struct GStruct15
    {
        public double Width;
        public double Height;
        public double PowTwoWidth;
        public double PowTwoHeight;
        public double PowTwoEccentricity;
        public int CalcAccuracy;
        public double Length;
        public double[] CachedLengths;

        public GStruct15(double width, double height, int calcAccuracy)
        {
            this.Width = width;
            this.Height = height;
            this.PowTwoHeight = height * height;
            this.PowTwoWidth = width * width;
            this.PowTwoEccentricity = 1.0 - this.PowTwoHeight / this.PowTwoWidth;
            this.CachedLengths = new double[90];
            this.CalcAccuracy = calcAccuracy;
            this.Length = 0.0;
        }

        public void CalculateLengthCash()
        {
            for (int index = 0; index < 90; ++index)
            {
                double angle = 0.01745329 * (double)(index + 1);
                double curveLength = this.GetCurveLength(0.01745329 * (double)index, angle);
                double num = index > 0 ? this.CachedLengths[index - 1] : 0.0;
                this.CachedLengths[index] = num + curveLength;
            }
            this.Length = this.CachedLengths[89] * 4.0;
        }

        public double GetCurveLength(double startAngle, double angle)
        {
            if (Math.Abs(startAngle - angle) < 1E-10)
                return 0.0;
            double num1 = Math.Cos(angle);
            double num2 = Math.Cos(startAngle);
            double num3 = this.Height / Math.Sqrt(1.0 - this.PowTwoEccentricity * (num1 * num1));
            double num4 = this.Height / Math.Sqrt(1.0 - this.PowTwoEccentricity * (num2 * num2));
            double num5 = num3 * num1;
            double num6 = num2;
            double num7 = num4 * num6;
            double num8 = Math.Abs(num5 - num7) / (double)this.CalcAccuracy;
            double num9 = num7;
            double d = Math.Sqrt(this.PowTwoHeight * (1.0 - num9 * num9 / this.PowTwoWidth));
            double curveLength = 0.0;
            if (double.IsNaN(d))
                d = 0.0;
            for (int index = 0; index < this.CalcAccuracy; ++index)
            {
                int num10 = angle > Math.PI ? -1 : 1;
                double num11 = num9 - num8 * (double)num10;
                double num12 = Math.Sqrt(
                    this.PowTwoHeight * (1.0 - num11 * num11 / this.PowTwoWidth)
                );
                double num13 = num9 - num11;
                double num14 = d - num12;
                curveLength += Math.Sqrt(num13 * num13 + num14 * num14);
                num9 = num11;
                d = num12;
            }
            return curveLength;
        }

        public float GetAngle(float length)
        {
            if ((double)Math.Abs(length) < 1.0 / 1000.0)
                return 0.0f;
            if ((double)length < 0.0)
                throw new Exception("Length must be positive or zero");
            float num = length / (float)this.CachedLengths[89];
            if ((double)num < 1.0)
                return this.method_0(length);
            if ((double)num > 1.0 && (double)num < 2.0)
                return (float)(
                    90.0
                    + (90.0 - (double)this.method_0(2f * (float)this.CachedLengths[89] - length))
                );
            if ((double)num > 2.0 && (double)num < 3.0)
                return 180f + this.method_0(length - 2f * (float)this.CachedLengths[89]);
            return (double)num > 3.0 && (double)num < 4.0
                ? (float)(
                    270.0
                    + (90.0 - (double)this.method_0(4f * (float)this.CachedLengths[89] - length))
                )
                : num * 90f;
        }

        public double GetCashLength(int angle)
        {
            if (angle == 0)
                return 0.0;
            if (angle < 0)
                throw new Exception("Angle must be positive or zero");
            float num = (float)angle / 90f;
            if ((double)num < 1.0)
                return this.CachedLengths[angle - 1];
            if ((double)num > 1.0 && (double)num < 2.0)
                return this.CachedLengths[89]
                    + (this.CachedLengths[89] - this.CachedLengths[179 - angle]);
            if ((double)num > 2.0 && (double)num < 3.0)
                return this.CachedLengths[89] * 2.0 + this.CachedLengths[angle - 180];
            return (double)num > 3.0 && (double)num < 4.0
                ? this.CachedLengths[89] * 3.0
                    + (this.CachedLengths[89] - this.CachedLengths[359 - angle])
                : (double)num * this.CachedLengths[89];
        }

        private float method_0(float length)
        {
            int index1 = 0;
            for (int index2 = 0; index2 < this.CachedLengths.Length; ++index2)
            {
                if ((double)length - this.CachedLengths[index2] < 0.0)
                {
                    index1 = index2;
                    break;
                }
            }
            int index3 = index1 - 1;
            double num1 = index3 < 0 ? 0.0 : this.CachedLengths[index3];
            double num2 = this.CachedLengths[index1] - num1;
            double num3 = ((double)length - num1) / num2;
            return (float)index1 + (float)num3;
        }
    }
}
