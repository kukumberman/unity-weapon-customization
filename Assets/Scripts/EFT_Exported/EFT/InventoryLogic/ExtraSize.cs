using UnityEngine;

namespace EFT.InventoryLogic
{
    public struct ExtraSize
    {
        public int Left;
        public int Right;
        public int Up;
        public int Down;
        public int ForcedLeft;
        public int ForcedRight;
        public int ForcedUp;
        public int ForcedDown;

        public static ExtraSize Merge(ExtraSize op1, ExtraSize op2)
        {
            return new ExtraSize
            {
                Left = Mathf.Max(op1.Left, op2.Left),
                Right = Mathf.Max(op1.Right, op2.Right),
                Up = Mathf.Max(op1.Up, op2.Up),
                Down = Mathf.Max(op1.Down, op2.Down),
                ForcedLeft = op1.ForcedLeft + op2.ForcedLeft,
                ForcedRight = op1.ForcedRight + op2.ForcedRight,
                ForcedUp = op1.ForcedUp + op2.ForcedUp,
                ForcedDown = op1.ForcedDown + op2.ForcedDown
            };
        }

        public Vector2Int Apply(int width, int height)
        {
            return new Vector2Int(
                width + Left + Right + ForcedLeft + ForcedRight,
                height + Up + Down + ForcedUp + ForcedDown
            );
        }

        public override string ToString()
        {
            return string.Concat(
                new object[]
                {
                    "Left: ",
                    Left,
                    "\nRight: ",
                    Right,
                    "\nUp: ",
                    Up,
                    "\nDown: ",
                    Down,
                    "\nForcedLeft: ",
                    ForcedLeft,
                    "\nForcedRight: ",
                    ForcedRight,
                    "\nForcedUp: ",
                    ForcedUp,
                    "\nForcedDown: ",
                    ForcedDown
                }
            );
        }
    }
}
