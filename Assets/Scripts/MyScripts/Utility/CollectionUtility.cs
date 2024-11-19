using System;
using System.Collections.Generic;

public static class CollectionUtility
{
    public static void ShuffleNonAlloc<T>(IList<T> list, Random random)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = random.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
}
