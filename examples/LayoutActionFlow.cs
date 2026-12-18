// Spine layout for OutSystems 11 actions: global server actions, global client
// actions and screen actions (Reactive/Mobile and Traditional Web screens/blocks).
// Paste this as the applyModelApiCode `code` argument. Replace ONLY the `var act = ...`
// line. One action per call. The host appends eSpace.Save; do not call Save. The text
// must end at the final brace.
// imports: OutSystems.Model, OutSystems.Model.Logic, OutSystems.Model.Logic.Nodes  (never System)
// Positions only: never change connectors, conditions, expressions or nodes.
// Sandbox-compliant (servicestudio-mcp-oml §1.1, contract 6): only foreach loops; no local
// functions, no for/while/do, no lambdas stored in variables, no recursion, no sized arrays.
//
// Entry line (pick ONE; the rest of the lambda is identical):
//   var act = eSpace.ServerActions.Named("SuaServerAction");
//   var act = eSpace.ClientActions.Named("SuaClientAction");
//   Reactive/Mobile screen:
//   var act = eSpace.MobileFlows.SelectMany(f => f.Nodes).OfType<OutSystems.Model.UI.Mobile.IMobileScreen>().First(s => s.Name == "MinhaTela").ScreenActions.Named("MinhaAction");
//   Reactive/Mobile block:
//   var act = eSpace.MobileFlows.SelectMany(f => f.Nodes).OfType<OutSystems.Model.UI.Mobile.IMobileBlock>().First(b => b.Name == "MeuBloco").ScreenActions.Named("MinhaAction");
//   Traditional Web screen:
//   var act = eSpace.WebFlows.SelectMany(f => f.Nodes).OfType<OutSystems.Model.UI.Web.IWebScreen>().First(s => s.Name == "MinhaTela").ScreenActions.Named("MinhaAction");
//   Traditional Web block:
//   var act = eSpace.WebFlows.SelectMany(f => f.GetAllDescendantsOfType<OutSystems.Model.UI.Web.IWebBlock>()).First(b => b.Name == "MeuBloco").ScreenActions.Named("MinhaAction");
//
// Layout rules: spine column 0 (the child where other branches rejoin, else the
// longest path), other branches in +1, +2... on the next row; For Each body one
// column right on the same row; exception handlers in their own columns; fixed
// row step CH=2300 so connector labels are never truncated; comments on the exact
// row of their linked node, in columns to the right, reflowed to WRAP=75 chars.
// Verified live on a real server action flow (41 nodes, 5 comments): 0 shared
// cells, 0 upward forward edges, every comment on its node's row.

eSpace => {
    // >>> Replace this ONE line for the action kind/name you want (see header).
    var act = eSpace.ServerActions.Named("SuaServerAction");
    var all = act.Nodes.ToList();
    var actionName = act.Name;

    // Grid (canvas units). One fixed row step for the whole flow.
    const int X0 = 3200, Y0 = 800, CW = 2160, CH = 2300;
    // Comment text metrics. The Model API exposes neither width nor height, so both are estimated.
    const int CHAR_W = 24, PAD = 320, MIN_BOX = 1600, MAX_BOX = 6600, BOXLINE = 700;
    // WRAP = maximum characters per comment line. Long comments are reflowed to this width.
    const int WRAP = 75;
    // RIGHT_LEG = horizontal room reserved after a comment box before opening the next column.
    // CMGAP = minimum vertical clearance between two boxes that must not share a column.
    const int RIGHT_LEG = 1400, CMGAP = 700;

    // Raw outgoing edges per node. Comments have no flow edges.
    var raw = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, List<OutSystems.Model.Logic.Nodes.IActionNode>>();
    foreach (var n in all) {
        var r = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
        if (n is OutSystems.Model.Logic.Nodes.ICommentNode) { raw[n] = r; continue; }
        if (n is OutSystems.Model.Logic.Nodes.IIfNode i) { r.Add(i.TrueTarget); r.Add(i.FalseTarget); }
        else if (n is OutSystems.Model.Logic.Nodes.ISwitchNode s) { foreach (var c in s.Conditions) r.Add(c.Target); r.Add(s.OtherwiseTarget); }
        else if (n is OutSystems.Model.Logic.Nodes.IForEachNode f) { r.Add(f.CycleTarget); r.Add(f.Target); }
        else foreach (var c in n.Connectors) r.Add(c.Target);
        raw[n] = r;
    }

    // Step budgets for the foreach-only walks (worst case: 2 per node + 1 per edge).
    var tokens = new List<int>();
    foreach (var n in all) {
        tokens.Add(0);
        tokens.Add(0);
        foreach (var t in raw[n]) { tokens.Add(0); tokens.Add(0); }
    }

    // Start node: every action flow kind has one (server, client, screen actions).
    var start = all.FirstOrDefault(n => n is OutSystems.Model.Logic.Nodes.IStartNode);
    if (start == null) throw new Exception("sem start " + actionName);

    // 1) Back edges via an iterative DFS on an explicit stack, so loops never inflate depth.
    var back = new HashSet<(OutSystems.Model.Logic.Nodes.IActionNode, OutSystems.Model.Logic.Nodes.IActionNode)>();
    var state = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, int>();
    var nextIdx = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, int>();
    var dfsRoots = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
    dfsRoots.Add(start);
    foreach (var n in all) dfsRoots.Add(n);
    foreach (var root in dfsRoots) {
        if (state.ContainsKey(root)) continue;
        if (root is OutSystems.Model.Logic.Nodes.ICommentNode) continue;
        var stack = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
        state[root] = 1;
        nextIdx[root] = 0;
        stack.Add(root);
        foreach (var token in tokens) {
            if (stack.Count == 0) break;
            var n = stack[stack.Count - 1];
            if (nextIdx[n] == raw[n].Count) {
                state[n] = 2;
                stack.RemoveAt(stack.Count - 1);
                continue;
            }
            var t = raw[n][nextIdx[n]];
            nextIdx[n] = nextIdx[n] + 1;
            if (t == null) continue;
            if (!state.ContainsKey(t)) {
                state[t] = 1;
                nextIdx[t] = 0;
                stack.Add(t);
            } else if (state[t] == 1) {
                back.Add((n, t));
            }
        }
    }

    // 2) Forward edges (raw minus back edges, duplicates removed).
    var fwd = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, List<OutSystems.Model.Logic.Nodes.IActionNode>>();
    foreach (var n in all) {
        var r = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
        foreach (var t in raw[n]) {
            if (t == null) continue;
            if (back.Contains((n, t))) continue;
            if (r.Contains(t)) continue;
            r.Add(t);
        }
        fwd[n] = r;
    }

    // 3) Longest path from each node (depth): bounded relaxation passes over the DAG.
    var L = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, int>();
    foreach (var n in all) L[n] = 0;
    foreach (var pass in all) {
        var changed = false;
        foreach (var n in all) {
            foreach (var t in fwd[n]) {
                var candidate = L[t] + 1;
                if (L[n] < candidate) { L[n] = candidate; changed = true; }
            }
        }
        if (!changed) break;
    }

    // 4) Reachability per node over forward edges (same bounded stack walk).
    var reach = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, HashSet<OutSystems.Model.Logic.Nodes.IActionNode>>();
    foreach (var n in all) {
        var vis = new HashSet<OutSystems.Model.Logic.Nodes.IActionNode>();
        var st = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
        foreach (var t in fwd[n]) st.Add(t);
        foreach (var token in tokens) {
            if (st.Count == 0) break;
            var x = st[st.Count - 1];
            st.RemoveAt(st.Count - 1);
            if (!vis.Add(x)) continue;
            foreach (var t in fwd[x]) if (!vis.Contains(t)) st.Add(t);
        }
        reach[n] = vis;
    }

    // 5) Outgoing edges with placement offsets per node.
    //    For each node with multiple children: the child where the other branches
    //    rejoin goes on the spine (dc 0, dr 1); otherwise the longest-path child.
    //    Remaining children go to +1, +2... on the next row (dc++, dr 1).
    //    For Each: CycleTarget (body) is one column right on the SAME row; Target (exit) goes down.
    var outs = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, List<(OutSystems.Model.Logic.Nodes.IActionNode t, int dc, int dr, bool spine)>>();
    foreach (var n in all) {
        var r = new List<(OutSystems.Model.Logic.Nodes.IActionNode t, int dc, int dr, bool spine)>();
        if (n is OutSystems.Model.Logic.Nodes.IForEachNode fe) {
            if (fe.CycleTarget != null && !back.Contains((n, fe.CycleTarget))) r.Add((fe.CycleTarget, 1, 0, false));
            if (fe.Target != null && !back.Contains((n, fe.Target))) r.Add((fe.Target, 0, 1, true));
            outs[n] = r;
            continue;
        }
        var kids = fwd[n];
        if (kids.Count > 0) {
            OutSystems.Model.Logic.Nodes.IActionNode sp = null;
            if (kids.Count > 1) {
                foreach (var k in kids) {
                    var othersRejoin = true;
                    foreach (var o in kids) if (o != k && !reach[o].Contains(k)) othersRejoin = false;
                    if (othersRejoin) { sp = k; break; }
                }
            }
            if (sp == null) {
                sp = kids[0];
                foreach (var k in kids) if (L[k] > L[sp]) sp = k;
            }
            r.Add((sp, 0, 1, true));
            var dc = 1;
            foreach (var k in kids) {
                if (k != sp) {
                    r.Add((k, dc, 1, false));
                    dc = dc + 1;
                }
            }
        }
        outs[n] = r;
    }

    // 6) Place each component: Start first (col 0), then every exception handler
    //    component two columns right of everything placed so far.
    var col = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, int>();
    var row = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, int>();
    var used = new HashSet<(int, int)>();
    var roots = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
    roots.Add(start);
    foreach (var n in all) if (n is OutSystems.Model.Logic.Nodes.IExceptionHandlerNode && n != start) roots.Add(n);

    foreach (var root in roots) {
        if (col.ContainsKey(root)) continue;
        var rootCol = 0;
        if (root != start) rootCol = col.Count == 0 ? 0 : col.Values.Max() + 2;

        var comp = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
        var vis = new HashSet<OutSystems.Model.Logic.Nodes.IActionNode>();
        var st = new List<OutSystems.Model.Logic.Nodes.IActionNode>();
        st.Add(root);
        foreach (var token in tokens) {
            if (st.Count == 0) break;
            var x = st[st.Count - 1];
            st.RemoveAt(st.Count - 1);
            if (col.ContainsKey(x) || !vis.Add(x)) continue;
            comp.Add(x);
            foreach (var t in fwd[x]) st.Add(t);
        }

        var preds = new Dictionary<OutSystems.Model.Logic.Nodes.IActionNode, List<(OutSystems.Model.Logic.Nodes.IActionNode p, int dc, int dr, bool spine)>>();
        foreach (var n in comp) preds[n] = new List<(OutSystems.Model.Logic.Nodes.IActionNode p, int dc, int dr, bool spine)>();
        foreach (var n in comp) {
            foreach (var e in outs[n]) if (preds.ContainsKey(e.t)) preds[e.t].Add((n, e.dc, e.dr, e.spine));
        }

        var pending = new List<OutSystems.Model.Logic.Nodes.IActionNode>(comp);
        foreach (var step in tokens) {
            if (pending.Count == 0) break;
            OutSystems.Model.Logic.Nodes.IActionNode n = null;
            foreach (var x in pending) {
                var ok = true;
                foreach (var p in preds[x]) if (!col.ContainsKey(p.p)) ok = false;
                if (ok) { n = x; break; }
            }
            if (n == null) throw new Exception("LAYOUT-CHECK cycle");
            pending.Remove(n);
            var c = rootCol;
            var rw = 0;
            var has = false;
            var hasSpine = false;
            foreach (var p in preds[n]) {
                var pc = col[p.p] + p.dc;
                var pr = row[p.p] + p.dr;
                if (!has) rw = pr;
                else if (pr > rw) rw = pr;
                if (p.spine) {
                    if (!hasSpine || pc < c) c = pc;
                    hasSpine = true;
                } else if (!hasSpine && (!has || pc < c)) {
                    c = pc;
                }
                has = true;
            }
            foreach (var cell in used.ToList()) {
                if (!used.Contains((c, rw))) break;
                c = c + 1;
            }
            col[n] = c;
            row[n] = rw;
            used.Add((c, rw));
        }
    }

    // Completion gate: no shared cell, no forward edge pointing upward.
    var upward = new List<string>();
    foreach (var n in col.Keys) {
        foreach (var e in outs[n]) {
            if (col.ContainsKey(e.t) && row[e.t] < row[n]) upward.Add(n.GetType().Name + "->" + e.t.GetType().Name);
        }
    }
    if (used.Count != col.Count || upward.Count > 0) throw new Exception("LAYOUT-CHECK failed: " + string.Join(",", upward));

    // Comments: reflow text into lines of at most WRAP chars (break on spaces; a
    // single word longer than WRAP stays whole, like the older wrapText helper).
    var comments = all.OfType<OutSystems.Model.Logic.Nodes.ICommentNode>().ToList();
    var wrapped = new Dictionary<OutSystems.Model.Logic.Nodes.ICommentNode, List<string>>();
    foreach (var cm in comments) {
        var outp = new List<string>();
        var text = cm.Text ?? "";
        foreach (var rawLine in text.Split('\n')) {
            var line = rawLine;
            foreach (var ch in rawLine) {
                if (line.Length <= WRAP) break;
                var cut = line.LastIndexOf(' ', WRAP);
                if (cut <= 0) {
                    var sp = line.IndexOf(' ', WRAP);
                    cut = sp < 0 ? line.Length : sp;
                }
                outp.Add(line.Substring(0, cut).TrimEnd());
                line = line.Substring(cut).TrimStart();
            }
            outp.Add(line);
        }
        wrapped[cm] = outp;
    }

    // A comment is linked to the first connected target node that was placed.
    var linked = new Dictionary<OutSystems.Model.Logic.Nodes.ICommentNode, OutSystems.Model.Logic.Nodes.IActionNode>();
    foreach (var cm in comments) {
        foreach (var c in cm.Connectors) {
            var t = c.Target as OutSystems.Model.Logic.Nodes.IActionNode;
            if (t != null && col.ContainsKey(t) && !linked.ContainsKey(cm)) linked[cm] = t;
        }
    }

    // Rule 1: comment sits on the ROW OF THE NODE IT IS LINKED TO.
    var baseOrdered = new List<OutSystems.Model.Logic.Nodes.ICommentNode>();
    foreach (var cm in comments) if (linked.ContainsKey(cm)) baseOrdered.Add(cm);
    var ordered = baseOrdered.OrderBy(cm => row[linked[cm]]).ToList();

    var cmY = new List<int>();
    var cmW = new List<int>();
    var cmH = new List<int>();
    foreach (var cm in ordered) {
        cmY.Add(CH * row[linked[cm]]);
        var wl = wrapped[cm];
        var maxseg = 0;
        foreach (var l in wl) if (l.Length > maxseg) maxseg = l.Length;
        var width = maxseg * CHAR_W + PAD;
        if (width < MIN_BOX) width = MIN_BOX;
        if (width > MAX_BOX) width = MAX_BOX;
        cmW.Add(width);
        cmH.Add(wl.Count * BOXLINE);
    }

    // Rule 2: all comments start in one column right of the flow; a new column
    // opens only when two comment boxes really overlap vertically.
    var maxC = col.Values.Max();
    var spineX = X0 + (maxC + 1) * CW + RIGHT_LEG;
    var nextX = spineX;
    var cmX = new List<int>();
    var prior = new List<int>();
    foreach (var cm in ordered) {
        var k = cmX.Count;
        var placed = -1;
        foreach (var j in prior) {
            var dy = cmY[k] - cmY[j];
            if (dy < 0) dy = -dy;
            var need = cmH[j] / 2 + CMGAP + cmH[k] / 2;
            if (dy < need && cmX[j] + cmW[j] + RIGHT_LEG > nextX) placed = j;
        }
        nextX = placed >= 0 ? cmX[placed] + cmW[placed] + RIGHT_LEG : spineX;
        cmX.Add(nextX);
        prior.Add(k);
    }

    foreach (var n in col.Keys) {
        n.HorizontalPosition = X0 + col[n] * CW;
        n.VerticalPosition = Y0 + CH * row[n];
    }
    var ck = 0;
    foreach (var cm in ordered) {
        cm.HorizontalPosition = cmX[ck];
        cm.VerticalPosition = cmY[ck] + Y0;
        ck = ck + 1;
    }

    var minX = 0;
    var hasMin = false;
    foreach (var n in col.Keys) {
        if (!hasMin || n.HorizontalPosition < minX) { minX = n.HorizontalPosition; hasMin = true; }
    }
    if (hasMin && minX < 800) {
        var dx = 800 - minX;
        foreach (var n in col.Keys) n.HorizontalPosition = n.HorizontalPosition + dx;
        foreach (var cm in ordered) cm.HorizontalPosition = cm.HorizontalPosition + dx;
    }
}
