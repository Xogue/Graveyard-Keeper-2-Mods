using System.Collections.Generic;
using NodeCanvas.Framework;

namespace Asylum.SkipSermon
{
    internal sealed class SermonSession
    {
        internal SermonSession(CustomFlowScript owner, Graph graph)
        {
            Owner = owner;
            Graph = graph;
        }

        internal CustomFlowScript Owner { get; }

        internal Graph Graph { get; }

        internal bool SkipRequested { get; private set; }

        internal bool Ended { get; private set; }

        internal readonly HashSet<MovementComponent> Movements = new HashSet<MovementComponent>();

        internal bool Owns(Node node)
        {
            return !Ended && node.graph == Graph;
        }

        internal void RequestSkip()
        {
            if (!Ended)
            {
                SkipRequested = true;
            }
        }

        internal void End()
        {
            Ended = true;
            Movements.Clear();
        }
    }
}
