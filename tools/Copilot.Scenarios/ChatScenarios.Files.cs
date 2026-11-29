using Copilot.Cqrs;
using Copilot.Harness.Testing;
using Copilot.Modules.Files.Commands;
using Copilot.Modules.Runs.Threads;

namespace Copilot.Scenarios;

public static partial class ChatScenarios
{
    private static async Task<string?> Attachments(RunsFixture f)
    {
        var file = await f.As(f.Erin, m => m.Send(new UploadFileCommand(f.Workspace, "hoa-don.csv", "", "a,b\n1,2\n"u8.ToArray())).AsTask());
        var (turn, _) = await f.ChatAsync(f.Erin, Turn(f, "xem file") with { FileIds = [file.Id] }, ScriptedTurn.Say("ok"));
        var detail = await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask());
        var question = detail.Messages.Single(m => m.Role == "user").Text;
        var sent = f.Model.Current is ScriptedChatClient model ? model.Requests[0].Messages.Last().Text : "";
        var stolen = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(Turn(f, "lấy file") with { FileIds = [file.Id] }).AsTask()));
        var download = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Query(new GetFileQuery(file.Id)).AsTask()));
        return Expect(file.MediaType == "text/csv" && file.SizeBytes == 8, $"upload {file.MediaType} {file.SizeBytes}")
            ?? Expect(question.EndsWith(file.Manifest, StringComparison.Ordinal), $"stored message: {question}")
            ?? Expect(sent.Contains($"file:{file.Id}", StringComparison.Ordinal), "the model did not see the attachment")
            ?? Expect(stolen?.Reason == "FILE_NOT_FOUND", "another user attached someone else's file")
            ?? Expect(download?.Reason == "FILE_NOT_FOUND", "another user downloaded someone else's file");
    }

    private static async Task<string?> Feedback(RunsFixture f)
    {
        var (turn, _) = await f.ChatAsync(f.Erin, Turn(f, "câu hỏi để chấm"), ScriptedTurn.Say("câu trả lời sai"));
        var answer = (await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask())).Messages.Single(m => m.Role == "assistant");
        await f.As(f.Erin, m => m.Send(new RateMessageCommand(answer.Id, 1, "")).AsTask());
        await f.As(f.Erin, m => m.Send(new RateMessageCommand(answer.Id, -1, "sai số liệu")).AsTask());
        var other = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(new RateMessageCommand(answer.Id, -1, "")).AsTask()));
        var question = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Send(new RateMessageCommand(turn.UserMessageId, -1, "")).AsTask()));
        var list = await f.As(f.Gina, m => m.Query(new ListFeedbackQuery(f.Workspace, -1)).AsTask());
        var mine = list.SingleOrDefault(x => x.MessageId == answer.Id);
        return Expect(mine is { Rating: -1, Reason: "sai số liệu", Question: "câu hỏi để chấm", Answer: "câu trả lời sai" }, "vote not replaced or not listed")
            ?? Expect(other?.Reason == "THREAD_NOT_FOUND", "another user voted on someone else's answer")
            ?? Expect(question?.Reason == "THREAD_MESSAGE_NOT_FOUND", "a question was rated");
    }
}
