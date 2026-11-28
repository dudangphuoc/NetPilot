using Copilot.Contracts.V1;
using V1 = Copilot.Contracts.V1;
using Copilot.Harness;
using Google.Protobuf.WellKnownTypes;
using H = Copilot.Harness;

namespace Copilot.Channels.Connect;

/// <summary>Harness RunEvent -> proto AgentEvent (one wire format for every client).</summary>
public static class EventMapper
{
    public static AgentEvent ToProto(H.RunEvent e)
    {
        var ev = new AgentEvent { RunId = e.RunId, Seq = e.Seq, At = Timestamp.FromDateTimeOffset(e.At) };
        switch (e)
        {
            case H.RunStarted s: ev.RunStarted = new V1.RunStarted { ThreadId = s.ThreadId, Agent = s.Agent }; break;
            case H.TextDelta t: ev.TextDelta = new V1.TextDelta { MessageId = t.MessageId, Delta = t.Delta }; break;
            case H.ReasoningDelta r: ev.ReasoningDelta = new V1.ReasoningDelta { MessageId = r.MessageId, Delta = r.Delta }; break;
            case H.ToolCallStarted c: ev.ToolCallStart = new V1.ToolCallStart { CallId = c.CallId, Tool = c.Tool }; break;
            case H.ToolCallArguments a: ev.ToolCallArgs = new V1.ToolCallArgs { CallId = a.CallId, Delta = a.ArgsJson }; break;
            case H.ToolCallCompleted r: ev.ToolResult = new V1.ToolResult { CallId = r.CallId, ResultJson = r.ResultJson, IsError = r.IsError }; break;
            case H.RunFinished f: ev.RunFinished = new V1.RunFinished { Reason = f.Reason, Usage = new V1.Usage { InputTokens = (int)f.InputTokens, OutputTokens = (int)f.OutputTokens } }; break;
            case H.StepStarted st: ev.StepStarted = new V1.StepStarted { Step = st.Step, Type = st.Kind }; break;
            case H.StepFinished sf:
                ev.StepFinished = new V1.StepFinished
                {
                    Step = sf.Step, Type = sf.Kind, InputTokens = sf.InputTokens, OutputTokens = sf.OutputTokens, DurationMs = sf.DurationMs, Model = sf.Model,
                };
                break;
            case H.ApprovalRequested ar: ev.ApprovalRequested = new V1.ApprovalRequested { ApprovalId = ar.ApprovalId, CallId = ar.CallId, Tool = ar.Tool, ArgsJson = ar.ArgsJson, Rule = ar.Rule }; break;
            case H.ApprovalResolved ap: ev.ApprovalResolved = new V1.ApprovalResolved { ApprovalId = ap.ApprovalId, State = ap.Approved ? "approved" : "rejected", DecidedBy = ap.DecidedBy }; break;
            case H.ClientToolRequested ct: ev.ToolCallStart = new V1.ToolCallStart { CallId = ct.CallId, Tool = ct.Tool, ClientSide = true }; break;
            case H.RunSuspended su: ev.RunSuspended = new V1.RunSuspended { Reason = su.Reason, PendingCount = su.PendingCount }; break;
            case H.RunFailed x: ev.RunError = new V1.RunError { Code = x.Code, Message = x.Message }; break;
            case H.NodeEntered n: ev.NodeEntered = new V1.NodeEntered { Node = n.Node, Detail = n.Detail }; break;
            case H.NodeExited n: ev.NodeExited = new V1.NodeExited { Node = n.Node, Outcome = n.Outcome, DurationMs = n.DurationMs }; break;
        }
        return ev;
    }
}
