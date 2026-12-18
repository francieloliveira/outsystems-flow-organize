// Throw-probe for the layout result of any action (server, client, screen).
// Paste as the applyModelApiCode `code` when asked not to change anything (edit session
// is still required; saves nothing). Replace ONLY the `var act = ...` line using the
// same table as examples/LayoutActionFlow.cs.
// imports: OutSystems.Model, OutSystems.Model.Logic, OutSystems.Model.Logic.Nodes
// Sandbox-compliant: only foreach, no local functions, no for/while, no LINQ static calls.

eSpace => {
    // >>> Replace this ONE line for the action kind/name you want.
    var act = eSpace.ServerActions.Named("SuaServerAction");
    var all = act.Nodes.ToList();

    var nodes = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
    var comments = new List<OutSystems.Model.Logic.Nodes.ICommentNode>();
    foreach (var n in all) {
        if (n is OutSystems.Model.Logic.Nodes.ICommentNode cm) comments.Add(cm);
        else nodes.Add(n);
    }

    var cells = new HashSet<(int, int)>();
    var lastY = 0;
    var hasLast = false;
    foreach (var n in nodes) {
        cells.Add((n.HorizontalPosition, n.VerticalPosition));
        if (!hasLast || n.VerticalPosition > lastY) { lastY = n.VerticalPosition; hasLast = true; }
    }

    var bad = new List<string>();
    foreach (var cm in comments) {
        foreach (var c in cm.Connectors) {
            var t = c.Target as OutSystems.Model.Logic.Nodes.IActionNode;
            if (t == null) continue;
            if (cm.VerticalPosition != t.VerticalPosition) bad.Add("comment Y != node Y");
            if (cm.HorizontalPosition <= t.HorizontalPosition) bad.Add("comment X <= node X");
        }
        if (hasLast && cm.VerticalPosition > lastY) bad.Add("comment below last node");
    }

    var dup = nodes.Count - cells.Count;
    throw new Exception("PROBE: action=" + act.Name + " nodes=" + nodes.Count + " cells=" + cells.Count + " duplicateCells=" + dup + " comments=" + comments.Count + " problems=" + string.Join(";", bad));
}
