using FC_CutsceneSystem;
using UnityEngine;

/// <summary>Reads which line of a Fantacode graph is on screen, so staging can follow the dialogue without extra nodes.</summary>
public static class CineGraph
{
    public static CutsceneGraph Find(string id)
    {
        foreach (var g in UnityEngine.Object.FindObjectsByType<CutsceneGraph>(FindObjectsSortMode.None))
            if (g.graphName == id || g.name == id) return g;
        return null;
    }

    /// <summary>0 for the first line after Start, 1 for the next, ...; -1 when no line is showing.</summary>
    public static int Line(CutsceneGraph graph)
    {
        if (graph == null || !graph.IsExecuting || graph.nodes == null) return -1;
        NodeBase node = null;
        foreach (var n in graph.nodes)
            if (n.nodeType == NodeType.Start) node = n;

        for (int index = 0; node != null && index < graph.nodes.Count; index++)
        {
            NodeBase next = null;
            foreach (var port in node.output.connections)
                if (port.Node.nodeType == NodeType.Dialog) { next = port.Node; break; }
            if (next != null && next.working) return index;
            node = next;
        }
        return -1;
    }
}
