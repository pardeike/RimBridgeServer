using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimBridgeServer.Core;
using RimWorld;
using Verse;

namespace RimBridgeServer;

internal static class RimWorldDebugActions
{
    private sealed class ExecutionCapture
    {
        public object State { get; set; }

        public UiStateSnapshot UiState { get; set; }

        public long LogSequence { get; set; }

        public DebugTool DebugTool { get; set; }
    }

    private sealed class MapTargetResolution
    {
        public IntVec3 Cell { get; set; } = IntVec3.Invalid;

        public Thing Thing { get; set; }

        public string Kind => Thing == null ? "cell" : "thing";
    }

    public static object ListDebugActionRootsResponse(bool includeHidden = false)
    {
        EnsureNodeGraph();

        var roots = Dialog_Debug.roots?
            .Where(entry => entry.Value != null)
            .Select(entry =>
            {
                PrepareStaticNode(entry.Value);
                return new
                {
                    TabDef = entry.Key,
                    Node = entry.Value
                };
            })
            .Where(entry => includeHidden || entry.Node.VisibleNow)
            .OrderBy(entry => entry.TabDef?.defName ?? entry.Node.Path ?? entry.Node.LabelNow ?? string.Empty, StringComparer.Ordinal)
            .ToList()
            ?? [];

        return new
        {
            success = true,
            devModeEnabled = Prefs.DevMode,
            rootCount = roots.Count,
            roots = roots.Select(entry => DescribeNode(entry.Node, entry.TabDef?.defName)).ToList()
        };
    }

    public static object ListDebugActionChildrenResponse(string path, bool includeHidden = false, int offset = 0)
    {
        if (!TryResolveNode(path, out var node, out var normalizedPath, out var error))
            return Failure(error);

        // A generated submenu such as Spawn thing... can hold thousands of children, so the list is paged.
        var children = GetChildren(node, includeHidden);
        var page = ResponseBudget.TakePage(children, offset, child => DescribeNode(child), out var pageInfo);
        return new
        {
            success = true,
            devModeEnabled = Prefs.DevMode,
            path = normalizedPath,
            childCount = children.Count,
            children = page,
            page = pageInfo
        };
    }

    public static object SearchDebugActionsResponse(string query, int limit = 50, bool includeHidden = false, bool supportedOnly = false, string requiredTargetKind = null, int offset = 0)
    {
        var normalizedQuery = query?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedQuery))
            return Failure("A non-empty query is required.");

        if (limit <= 0)
            limit = 50;

        // Generated submenus stay closed (see IsUnexpandedGenerated), which keeps the walk small. Breadth-first
        // order and the deadline remain as a guard for mod lists whose static tree is still large: shallow
        // actions are found first and the main thread is never held longer than the budget.
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        var searchedNodeCount = 0;
        var complete = true;
        var allMatches = new List<DebugActionSearchMatch>();
        foreach (var node in EnumerateDebugActionNodesBreadthFirst(includeHidden))
        {
            searchedNodeCount++;
            var match = TryCreateSearchMatch(node, normalizedQuery, supportedOnly, requiredTargetKind);
            if (match != null)
                allMatches.Add(match);
            if (deadline.ElapsedMilliseconds > SearchTimeBudgetMs)
            {
                complete = false;
                break;
            }
        }

        allMatches = allMatches
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.Path, StringComparer.Ordinal)
            .ToList();

        var totalMatchCount = allMatches.Count;
        var limitedMatches = allMatches.Take(limit).ToList();
        var matches = ResponseBudget.TakePage(limitedMatches, offset, match => (object)new
        {
            score = match.Score,
            matchFields = match.MatchFields,
            path = match.Path,
            node = DescribeNode(match.Node)
        }, out var page);

        return new
        {
            success = true,
            devModeEnabled = Prefs.DevMode,
            query = normalizedQuery,
            includeHidden,
            supportedOnly,
            requiredTargetKind = string.IsNullOrWhiteSpace(requiredTargetKind) ? null : requiredTargetKind.Trim(),
            limit,
            matchCount = limitedMatches.Count,
            totalMatchCount,
            truncated = totalMatchCount > limitedMatches.Count,
            searchComplete = complete,
            searchedNodeCount,
            searchHint = complete ? null : $"Searched the {searchedNodeCount} shallowest debug actions within {SearchTimeBudgetMs / 1000} s before the time budget ran out. Use a more specific query, list_debug_action_children on the relevant root, or a dedicated tool such as rimworld/spawn_thing.",
            page,
            matches
        };
    }

    public static object GetDebugActionResponse(string path, bool includeChildren = true, bool includeHiddenChildren = false, int offset = 0)
    {
        if (!TryResolveNode(path, out var node, out var normalizedPath, out var error))
            return Failure(error);

        var children = includeChildren ? GetChildren(node, includeHiddenChildren) : null;
        object pageInfo = null;
        var page = children == null ? null : ResponseBudget.TakePage(children, offset, child => DescribeNode(child), out pageInfo);
        return new
        {
            success = true,
            devModeEnabled = Prefs.DevMode,
            path = normalizedPath,
            node = DescribeNode(node),
            childCount = children?.Count ?? 0,
            children = page,
            page = pageInfo
        };
    }

    public static object ExecuteDebugActionResponse(
        string path,
        string pawnName = null,
        string pawnId = null,
        int? x = null,
        int? z = null,
        string thingId = null)
    {
        if (!TryResolveNode(path, out var node, out var normalizedPath, out var error))
            return Failure(error);

        var assessment = DebugActionExecutionPolicy.Evaluate(
            HasChildren(node),
            node.actionType.ToString(),
            node.action != null,
            node.pawnAction != null);

        if (!assessment.Supported)
        {
            return new
            {
                success = false,
                message = assessment.Reason,
                path = normalizedPath,
                node = DescribeNode(node),
                state = RimWorldState.ToolStateSnapshot()
            };
        }

        Pawn targetPawn = null;
        MapTargetResolution mapTarget = null;
        if (assessment.Kind == DebugActionExecutionKind.PawnTarget)
        {
            if (string.IsNullOrWhiteSpace(pawnName) && string.IsNullOrWhiteSpace(pawnId))
            {
                return new
                {
                    success = false,
                    message = $"Debug action '{normalizedPath}' requires a current-map pawn target. Provide pawnName or pawnId.",
                    path = normalizedPath,
                    node = DescribeNode(node),
                    requiredTargetKind = "pawn",
                    state = RimWorldState.ToolStateSnapshot()
                };
            }

            try
            {
                // The game's debug tool targets the pawns at a cell, including pawns held in a building there.
                targetPawn = RimWorldState.ResolveCurrentMapPawnIncludingHeld(pawnName, pawnId);
            }
            catch (Exception ex)
            {
                return new
                {
                    success = false,
                    message = $"Could not resolve pawn target for debug action '{normalizedPath}': {ex.Message}",
                    path = normalizedPath,
                    node = DescribeNode(node),
                    requiredTargetKind = "pawn",
                    state = RimWorldState.ToolStateSnapshot()
                };
            }
        }
        else if (assessment.Kind == DebugActionExecutionKind.MapTarget)
        {
            if (!TryResolveMapTarget(x, z, thingId, out mapTarget, out var mapTargetError))
            {
                return new
                {
                    success = false,
                    message = $"Could not resolve map target for debug action '{normalizedPath}': {mapTargetError}",
                    path = normalizedPath,
                    node = DescribeNode(node),
                    requiredTargetKind = "map",
                    mapTarget = (object)null,
                    state = RimWorldState.ToolStateSnapshot()
                };
            }
        }

        var before = CaptureExecution();

        try
        {
            if (RimBridgeMultiplayer.InSession)
            {
                EnterAsPlayer(node, assessment.Kind, assessment.Kind == DebugActionExecutionKind.PawnTarget ? targetPawn.PositionHeld : mapTarget?.Cell);
            }
            else if (assessment.Kind == DebugActionExecutionKind.PawnTarget)
            {
                node.pawnAction?.Invoke(targetPawn);
            }
            else if (assessment.Kind == DebugActionExecutionKind.MapTarget)
            {
                var pointerToken = RimBridgeVirtualPointer.PushTransientOverride(
                    RimWorldState.CellCenter(mapTarget.Cell).MapToUIPosition());
                try
                {
                    node.action?.Invoke();
                }
                finally
                {
                    RimBridgeVirtualPointer.PopTransientOverride(pointerToken);
                }
            }
            else
            {
                node.action?.Invoke();
            }
        }
        catch (Exception ex)
        {
            RefreshNode(node);
            var after = CaptureExecution();
            return new
            {
                success = false,
                message = $"Debug action '{normalizedPath}' failed: {ex.Message}",
                exceptionType = ex.GetType().FullName,
                path = normalizedPath,
                node = DescribeNode(node),
                targetPawn = targetPawn == null ? null : RimWorldState.DescribePawn(targetPawn),
                mapTarget = DescribeMapTarget(mapTarget),
                stateBefore = before.State,
                stateAfter = after.State,
                effects = DescribeEffects(before, after),
                followUp = DescribeMapTargetFollowUp(before, after)
            };
        }

        return RimBridgeMultiplayer.Settle(settled =>
        {
            RefreshNode(node);
            var completed = CaptureExecution();
            return new
            {
                success = settled,
                pending = settled ? (bool?)null : true,
                message = settled ? null : RimBridgeMultiplayer.PendingMessage("the debug action"),
                path = normalizedPath,
                node = DescribeNode(node),
                targetPawn = targetPawn == null ? null : RimWorldState.DescribePawn(targetPawn),
                mapTarget = DescribeMapTarget(mapTarget),
                stateBefore = before.State,
                stateAfter = completed.State,
                effects = DescribeEffects(before, completed),
                followUp = DescribeMapTargetFollowUp(before, completed)
            };
        });
    }

    // Multiplayer mods sync a debug action that the game enters through DebugActionNode.Enter, as from the debug
    // menu. Enter sets a debug tool for a map or pawn action. The tool then gets one click at the target cell, as from
    // a player. A pawn tool acts on every pawn at that cell, as in the game.
    private static void EnterAsPlayer(DebugActionNode node, DebugActionExecutionKind kind, IntVec3? targetCell)
    {
        var previousTool = DebugTools.curTool;
        node.Enter(null);
        if (kind == DebugActionExecutionKind.Direct)
            return;

        // A world target uses the world tile under the pointer, as the direct call does without a session.
        int? pointerToken = targetCell == null ? null : RimBridgeVirtualPointer.PushTransientOverride(RimWorldState.CellCenter(targetCell.Value).MapToUIPosition());
        try
        {
            DebugTools.curTool?.clickAction?.Invoke();
        }
        finally
        {
            if (pointerToken != null)
                RimBridgeVirtualPointer.PopTransientOverride(pointerToken.Value);
            DebugTools.curTool = previousTool;
        }
    }

    public static object SetDebugSettingResponse(string path, bool enabled)
    {
        if (!TryResolveNode(path, out var node, out var normalizedPath, out var error))
            return Failure(error);

        if (node.settingsField == null)
        {
            return new
            {
                success = false,
                message = $"Debug node '{normalizedPath}' is not a settings toggle.",
                path = normalizedPath,
                node = DescribeNode(node),
                state = RimWorldState.ToolStateSnapshot()
            };
        }

        var before = CaptureExecution();
        var previousValue = node.On;
        if (previousValue == enabled)
        {
            return new
            {
                success = true,
                changed = false,
                path = normalizedPath,
                value = previousValue,
                node = DescribeNode(node),
                stateBefore = before.State,
                stateAfter = before.State,
                effects = DescribeEffects(before, before)
            };
        }

        try
        {
            if (RimBridgeMultiplayer.InSession)
                EnterAsPlayer(node, DebugActionExecutionKind.Direct, null);
            else
                node.action?.Invoke();
        }
        catch (Exception ex)
        {
            RefreshNode(node);
            var after = CaptureExecution();
            return new
            {
                success = false,
                message = $"Setting debug toggle '{normalizedPath}' failed: {ex.Message}",
                exceptionType = ex.GetType().FullName,
                path = normalizedPath,
                value = node.On,
                node = DescribeNode(node),
                stateBefore = before.State,
                stateAfter = after.State,
                effects = DescribeEffects(before, after)
            };
        }

        return RimBridgeMultiplayer.Settle(settled => DescribeDebugSetting(node, normalizedPath, enabled, previousValue, before, settled));
    }

    private static object DescribeDebugSetting(DebugActionNode node, string normalizedPath, bool enabled, bool previousValue, ExecutionCapture before, bool settled)
    {
        RefreshNode(node);
        var completed = CaptureExecution();
        var currentValue = node.On;
        if (currentValue != enabled)
        {
            return new
            {
                success = false,
                pending = settled ? (bool?)null : true,
                changed = currentValue != previousValue,
                message = settled ? $"Debug setting '{normalizedPath}' did not reach the requested value '{enabled}'." : RimBridgeMultiplayer.PendingMessage("the debug setting"),
                path = normalizedPath,
                value = currentValue,
                node = DescribeNode(node),
                stateBefore = before.State,
                stateAfter = completed.State,
                effects = DescribeEffects(before, completed)
            };
        }

        return new
        {
            success = true,
            changed = currentValue != previousValue,
            path = normalizedPath,
            value = currentValue,
            node = DescribeNode(node),
            stateBefore = before.State,
            stateAfter = completed.State,
            effects = DescribeEffects(before, completed)
        };
    }

    public static object SetColonistJobLoggingResponse(string pawnName = null, string pawnId = null, bool enabled = true)
    {
        Pawn pawn;
        try
        {
            pawn = RimWorldState.ResolveCurrentMapColonist(pawnName, pawnId);
        }
        catch (Exception ex)
        {
            return new
            {
                success = false,
                message = $"Could not resolve current-map colonist for job logging: {ex.Message}",
                requestedPawnName = pawnName,
                requestedPawnId = pawnId,
                state = RimWorldState.ToolStateSnapshot()
            };
        }

        if (pawn.jobs == null)
        {
            return new
            {
                success = false,
                message = $"Colonist '{pawn.Name?.ToStringShort ?? pawn.LabelShort}' does not expose a job tracker.",
                pawn = RimWorldState.DescribePawn(pawn),
                state = RimWorldState.ToolStateSnapshot()
            };
        }

        var previousValue = pawn.jobs.debugLog;
        pawn.jobs.debugLog = enabled;
        var currentValue = pawn.jobs.debugLog;
        var logCursor = RimBridgeCapabilities.LogJournal?.LatestSequence ?? 0;

        return new
        {
            success = true,
            changed = currentValue != previousValue,
            enabled = currentValue,
            pawn = RimWorldState.DescribePawn(pawn),
            state = RimWorldState.ToolStateSnapshot(),
            logCursor,
            consumeLogs = new
            {
                tool = "rimbridge/list_logs",
                recommendedArguments = new
                {
                    afterSequence = logCursor,
                    minimumLevel = "info",
                    limit = 200
                },
                expectedBehavior = currentValue
                    ? "Job logging is now enabled for this colonist. Future pawn job transitions and related tracker events can appear in the normal bridge log journal as they happen. This tool does not wait for the next job change and may not produce an immediate log line."
                    : "Job logging is now disabled for this colonist. No new job-tracker lines are expected for this pawn after the returned cursor unless another tool or debug action enables it again.",
                usageHint = currentValue
                    ? "Poll rimbridge/list_logs with afterSequence from this response while the colonist works. Treat the returned cursor as the starting point for future job logs, not as proof that a new line was already emitted."
                    : "If you were already tailing rimbridge/list_logs for this colonist, you can stop after this cursor unless you are consuming unrelated logs."
            }
        };
    }

    private sealed class DebugActionSearchMatch
    {
        public DebugActionNode Node { get; set; }

        public string Path { get; set; }

        public int Score { get; set; }

        public List<string> MatchFields { get; set; } = [];
    }

    private static bool TryResolveNode(string path, out DebugActionNode node, out string normalizedPath, out string error)
    {
        node = null;
        normalizedPath = NormalizePath(path);
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedPath))
        {
            error = "A debug action path is required.";
            return false;
        }

        EnsureNodeGraph();
        node = Dialog_Debug.GetNode(normalizedPath);
        if (node == null)
        {
            error = $"Could not find debug action '{normalizedPath}'.";
            return false;
        }

        PrepareNode(node);
        return true;
    }

    private const int SearchTimeBudgetMs = 5000;

    private static IEnumerable<DebugActionNode> EnumerateDebugActionNodesBreadthFirst(bool includeHidden)
    {
        EnsureNodeGraph();

        var seenPaths = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<DebugActionNode>(Dialog_Debug.roots?
            .Where(entry => entry.Value != null)
            .Select(entry => entry.Value) ?? []);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            PrepareStaticNode(node);

            var path = node.Path?.Trim();
            if (!string.IsNullOrWhiteSpace(path) && (includeHidden || node.VisibleNow) && seenPaths.Add(path))
                yield return node;

            if (node.children == null)
                continue;

            foreach (var child in node.children)
            {
                if (child != null)
                    queue.Enqueue(child);
            }
        }
    }

    private static void EnsureNodeGraph()
    {
        Dialog_Debug.TrySetupNodeGraph();
    }

    private static void PrepareNode(DebugActionNode node)
    {
        if (node == null)
            return;

        node.TrySetupChildren();
        node.TrySort();
    }

    // Opening a childGetter node runs game code (a quest script's submenu test-runs the
    // quest once per option it lists), so walks and listings leave unopened ones closed.
    private static bool IsUnexpandedGenerated(DebugActionNode node)
    {
        return node != null && node.childGetter != null && !node.childrenSetup;
    }

    private static void PrepareStaticNode(DebugActionNode node)
    {
        if (!IsUnexpandedGenerated(node))
            PrepareNode(node);
    }

    private static void RefreshNode(DebugActionNode node)
    {
        if (node == null)
            return;

        node.cachedCheckOn = null;
        node.DirtyLabelCache();
        PrepareNode(node);
    }

    private static IEnumerable<DebugActionNode> EnumerateDebugActionNodes(bool includeHidden)
    {
        EnsureNodeGraph();

        var seenPaths = new HashSet<string>(StringComparer.Ordinal);
        var roots = Dialog_Debug.roots?
            .Where(entry => entry.Value != null)
            .Select(entry => entry.Value)
            .ToList()
            ?? [];

        foreach (var root in roots)
        {
            foreach (var node in EnumerateDebugActionNodes(root, includeHidden, seenPaths))
                yield return node;
        }
    }

    private static IEnumerable<DebugActionNode> EnumerateDebugActionNodes(DebugActionNode node, bool includeHidden, ISet<string> seenPaths)
    {
        if (node == null)
            yield break;

        PrepareStaticNode(node);

        var path = node.Path?.Trim();
        var shouldInclude = !string.IsNullOrWhiteSpace(path) && (includeHidden || node.VisibleNow);
        if (shouldInclude && seenPaths.Add(path))
            yield return node;

        if (node.children == null || node.children.Count == 0)
            yield break;

        foreach (var child in node.children)
        {
            if (child == null)
                continue;

            foreach (var nested in EnumerateDebugActionNodes(child, includeHidden, seenPaths))
                yield return nested;
        }
    }

    private static List<DebugActionNode> GetChildren(DebugActionNode node, bool includeHidden)
    {
        PrepareNode(node);
        if (node.children == null || node.children.Count == 0)
            return [];

        var children = new List<DebugActionNode>(node.children.Count);
        foreach (var child in node.children)
        {
            if (child == null)
                continue;

            PrepareStaticNode(child);
            if (!includeHidden && !child.VisibleNow)
                continue;

            children.Add(child);
        }

        return children;
    }

    private static bool HasChildren(DebugActionNode node)
    {
        return IsUnexpandedGenerated(node) || (node.children != null && node.children.Count > 0);
    }

    private static DebugActionSearchMatch TryCreateSearchMatch(DebugActionNode node, string query, bool supportedOnly, string requiredTargetKind)
    {
        PrepareStaticNode(node);

        var assessment = DebugActionExecutionPolicy.Evaluate(
            HasChildren(node),
            node.actionType.ToString(),
            node.action != null,
            node.pawnAction != null);

        if (supportedOnly && !assessment.Supported)
            return null;

        var normalizedTargetKind = requiredTargetKind?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedTargetKind) == false
            && !string.Equals(assessment.RequiredTargetKind, normalizedTargetKind, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var queryLower = query.Trim().ToLowerInvariant();
        var matchFields = new List<string>();
        var score = 0;

        score += ScoreField(node.Path, query, queryLower, "path", 400, 1000, matchFields);
        score += ScoreField(node.LabelNow, query, queryLower, "label", 350, 900, matchFields);
        score += ScoreField(node.category, query, queryLower, "category", 200, 500, matchFields);
        score += ScoreField(node.sourceAttribute?.name, query, queryLower, "source.name", 180, 450, matchFields);
        score += ScoreField(node.sourceAttribute?.category, query, queryLower, "source.category", 160, 425, matchFields);
        score += ScoreField(node.actionType.ToString(), query, queryLower, "actionType", 120, 300, matchFields);
        score += ScoreField(assessment.Kind.ToString(), query, queryLower, "execution.kind", 120, 300, matchFields);
        score += ScoreField(assessment.RequiredTargetKind, query, queryLower, "execution.requiredTargetKind", 110, 275, matchFields);

        var combinedText = string.Join(" ",
            new[]
            {
                node.Path,
                node.LabelNow,
                node.category,
                node.sourceAttribute?.name,
                node.sourceAttribute?.category,
                node.actionType.ToString(),
                assessment.Kind.ToString(),
                assessment.RequiredTargetKind
            }.Where(text => string.IsNullOrWhiteSpace(text) == false));

        var queryTokens = queryLower.Split(new[] { ' ', '\t', '-', '_', '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (queryTokens.Length > 1 && queryTokens.All(token => combinedText.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0))
        {
            score += 150;
            matchFields.Add("allTokens");
        }

        return score <= 0
            ? null
            : new DebugActionSearchMatch
            {
                Node = node,
                Path = node.Path ?? string.Empty,
                Score = score,
                MatchFields = matchFields
            };
    }

    private static int ScoreField(string value, string rawQuery, string queryLower, string fieldName, int containsScore, int exactScore, ICollection<string> matchFields)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        var trimmed = value.Trim();
        if (string.Equals(trimmed, rawQuery, StringComparison.OrdinalIgnoreCase))
        {
            matchFields.Add(fieldName + ".exact");
            return exactScore;
        }

        if (trimmed.IndexOf(queryLower, StringComparison.OrdinalIgnoreCase) >= 0)
        {
            matchFields.Add(fieldName);
            return containsScore;
        }

        return 0;
    }

    private static object DescribeNode(DebugActionNode node, string tabDefName = null)
    {
        PrepareStaticNode(node);
        var expandable = IsUnexpandedGenerated(node);
        var childCount = node.children?.Count ?? 0;
        var visibleChildCount = node.children?.Count(child => child != null && child.VisibleNow) ?? 0;
        var tabRootPath = ResolveTabRootPath(node);
        var (tabId, tabTitle) = ResolveTabMetadata(tabRootPath, tabDefName);
        var assessment = DebugActionExecutionPolicy.Evaluate(
            childCount > 0 || expandable,
            node.actionType.ToString(),
            node.action != null,
            node.pawnAction != null);
        var attribute = node.sourceAttribute;

        return new
        {
            path = node.Path,
            parentPath = node.parent?.Path,
            label = node.LabelNow,
            category = node.category ?? attribute?.category,
            actionType = node.actionType.ToString(),
            isRoot = node.IsRoot,
            visible = node.VisibleNow,
            active = node.ActiveNow,
            on = node.On,
            displayPriority = node.displayPriority,
            tabId,
            tabTitle,
            tabRootPath,
            tabDefName = tabDefName,
            hasChildren = childCount > 0 || expandable,
            expandable,
            childCount,
            visibleChildCount,
            hasDirectAction = node.action != null,
            hasPawnAction = node.pawnAction != null,
            hasSettingsToggle = node.settingsField != null,
            execution = new
            {
                kind = assessment.Kind.ToString(),
                supported = assessment.Supported,
                reason = string.IsNullOrWhiteSpace(assessment.Reason) ? null : assessment.Reason,
                requiredTargetKind = string.IsNullOrWhiteSpace(assessment.RequiredTargetKind) ? null : assessment.RequiredTargetKind
            },
            source = attribute == null
                ? null
                : new
                {
                    name = attribute.name,
                    category = attribute.category,
                    allowedGameStates = attribute.allowedGameStates.ToString(),
                    hideInSubMenu = attribute.hideInSubMenu,
                    requiresRoyalty = attribute.requiresRoyalty,
                    requiresIdeology = attribute.requiresIdeology,
                    requiresBiotech = attribute.requiresBiotech,
                    requiresAnomaly = attribute.requiresAnomaly,
                    requiresOdyssey = attribute.requiresOdyssey
                }
        };
    }

    private static bool TryResolveMapTarget(
        int? x,
        int? z,
        string thingId,
        out MapTargetResolution target,
        out string error)
    {
        target = null;
        error = string.Empty;
        var hasThingId = string.IsNullOrWhiteSpace(thingId) == false;
        var hasAnyCoordinate = x.HasValue || z.HasValue;

        if (hasThingId && hasAnyCoordinate)
        {
            error = "Provide either thingId or both x and z, not both target forms.";
            return false;
        }

        if (hasThingId)
        {
            try
            {
                var map = RimWorldState.CurrentMapOrThrow();
                var thing = RimWorldState.ResolveCurrentMapThing(thingId);
                if (!thing.Spawned || thing.Map != map || !thing.Position.InBounds(map))
                {
                    error = $"Thing '{thingId.Trim()}' is not spawned at a valid cell on the current map.";
                    return false;
                }

                target = new MapTargetResolution
                {
                    Cell = thing.Position,
                    Thing = thing
                };
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        if (x.HasValue != z.HasValue)
        {
            error = "Both x and z are required when targeting a map cell.";
            return false;
        }

        if (!x.HasValue)
        {
            error = "Provide thingId or both x and z.";
            return false;
        }

        try
        {
            var map = RimWorldState.CurrentMapOrThrow();
            var cell = new IntVec3(x.Value, 0, z.Value);
            if (!cell.InBounds(map))
            {
                error = $"Cell ({cell.x}, {cell.z}) is out of bounds for the current map.";
                return false;
            }

            target = new MapTargetResolution
            {
                Cell = cell
            };
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static object DescribeMapTarget(MapTargetResolution target)
    {
        if (target == null)
            return null;

        return new
        {
            kind = target.Kind,
            cell = new { x = target.Cell.x, z = target.Cell.z },
            thingId = RimWorldState.GetThingId(target.Thing),
            thing = target.Thing == null ? null : RimWorldState.DescribeThing(target.Thing),
            thingTargetIsPositional = target.Thing != null
        };
    }

    private static object DescribeMapTargetFollowUp(ExecutionCapture before, ExecutionCapture after)
    {
        if (after?.DebugTool == null || ReferenceEquals(before?.DebugTool, after.DebugTool))
            return null;

        return new
        {
            required = true,
            targetKind = "map",
            tool = "rimworld/click_cell",
            message = "The debug action opened another map-target stage. Use rimworld/click_cell to provide its next target."
        };
    }

    private static ExecutionCapture CaptureExecution()
    {
        return new ExecutionCapture
        {
            State = RimWorldState.ToolStateSnapshot(),
            UiState = RimWorldInput.GetUiState(),
            LogSequence = RimBridgeCapabilities.LogJournal?.LatestSequence ?? 0,
            DebugTool = DebugTools.curTool
        };
    }

    private static object DescribeEffects(ExecutionCapture before, ExecutionCapture after)
    {
        var logEntries = RimBridgeCapabilities.LogJournal?.GetEntries(limit: 50, afterSequence: before.LogSequence) ?? [];
        return new
        {
            logCount = logEntries.Count,
            logs = logEntries.Select(entry => new
            {
                sequence = entry.Sequence,
                level = entry.Level,
                message = entry.Message,
                source = entry.Source,
                repeatCount = entry.RepeatCount,
                timestampUtc = entry.TimestampUtc
            }).ToList(),
            windowCountDelta = after.UiState.WindowCount - before.UiState.WindowCount,
            openedWindowTypes = GetOpenedWindowTypes(before.UiState, after.UiState),
            closedWindowTypes = GetClosedWindowTypes(before.UiState, after.UiState),
            debugToolActiveBefore = before.DebugTool != null,
            debugToolActiveAfter = after.DebugTool != null,
            debugToolChanged = ReferenceEquals(before.DebugTool, after.DebugTool) == false
        };
    }

    private static List<string> GetOpenedWindowTypes(UiStateSnapshot before, UiStateSnapshot after)
    {
        var beforeCounts = CountWindowTypes(before);
        var afterCounts = CountWindowTypes(after);
        return DescribeWindowTypeDelta(beforeCounts, afterCounts);
    }

    private static List<string> GetClosedWindowTypes(UiStateSnapshot before, UiStateSnapshot after)
    {
        var beforeCounts = CountWindowTypes(before);
        var afterCounts = CountWindowTypes(after);
        return DescribeWindowTypeDelta(afterCounts, beforeCounts);
    }

    private static Dictionary<string, int> CountWindowTypes(UiStateSnapshot state)
    {
        return state.Windows
            .Where(window => string.IsNullOrWhiteSpace(window.Type) == false)
            .GroupBy(window => window.Type, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
    }

    private static List<string> DescribeWindowTypeDelta(IReadOnlyDictionary<string, int> baseline, IReadOnlyDictionary<string, int> updated)
    {
        var changed = new List<string>();
        foreach (var pair in updated)
        {
            baseline.TryGetValue(pair.Key, out var baselineCount);
            if (pair.Value <= baselineCount)
                continue;

            for (var i = baselineCount; i < pair.Value; i++)
                changed.Add(pair.Key);
        }

        return changed;
    }

    private static string ResolveTabRootPath(DebugActionNode node)
    {
        var path = node.Path;
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        var separator = path.IndexOf('\\');
        return separator < 0 ? path : path[..separator];
    }

    private static (string TabId, string TabTitle) ResolveTabMetadata(string tabRootPath, string tabDefName)
    {
        return tabRootPath switch
        {
            "Actions" => ("actions", "Actions/tools"),
            "Outputs" => ("output", "Output"),
            "Settings" => ("settings", "Settings"),
            _ => (string.IsNullOrWhiteSpace(tabDefName) ? string.Empty : tabDefName.ToLowerInvariant(), tabDefName ?? tabRootPath)
        };
    }

    private static object Failure(string message)
    {
        return new
        {
            success = false,
            message,
            devModeEnabled = Prefs.DevMode,
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    private static string NormalizePath(string path)
    {
        return string.IsNullOrWhiteSpace(path) ? string.Empty : path.Trim();
    }
}
