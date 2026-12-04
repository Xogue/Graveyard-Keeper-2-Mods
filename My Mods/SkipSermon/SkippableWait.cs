using System;
using System.Collections;

namespace Asylum.SkipSermon
{
    internal static class SkippableWait
    {
        // Only wrap presentation waits. Reward-bearing routines must finish normally.
        internal static IEnumerator Run(IEnumerator original, Func<bool> shouldSkip)
        {
            try
            {
                while (!shouldSkip() && original.MoveNext())
                {
                    yield return original.Current;
                }
            }
            finally
            {
                (original as IDisposable)?.Dispose();
            }
        }
    }
}
