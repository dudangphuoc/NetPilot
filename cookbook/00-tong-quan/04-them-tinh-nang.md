# 00/04 — Thêm một tính năng: từ `.proto` tới màn hình

Bài này đi qua **một lát cắt có thật**: `ProvidersService.ListMyModels` — chip "chọn model" của Chatbox. Làm theo đúng
thứ tự dưới đây cho tính năng mới của bạn; mỗi bước ghi file thật để mở ra đọc và lỗi hay gặp.

```
web (React)  ──api.providers.listMyModels()──►  ProvidersGrpcService  ──mediator.Query()──►  ListMyModelsQueryHandler
                     ▲ client sinh từ proto            (src/Channels, mỏng)                 (src/Modules, nghiệp vụ)
                     │                                                                              │ db.ListModelChoicesAsync()
proto/copilot/v1/providers.proto                                                     Sql/Llm/ListModelChoices.sql (+ [SqlQuery])
```

## 1. Hợp đồng: `proto/copilot/v1/<service>.proto`

```proto
rpc ListMyModels(ListMyModelsRequest) returns (ListMyModelsResponse);
message ListMyModelsRequest { string workspace_id = 1; }
message ModelChoice { string model = 1; string tier = 2; string connection = 3; string owner = 4; }
message ListMyModelsResponse { repeated ModelChoice models = 1; }
```

- Id là `string` (UUID), không dùng `int`. Chỉ **thêm** field với số mới; đổi/xoá field là phá vỡ (`buf breaking`, C-10).
- Kiểm: `(cd proto && buf lint)`.
- C# được sinh tự động khi build (`src/Framework/Copilot.Contracts`, `Grpc.Tools`); TypeScript: `cd web && npm run gen`.

## 2. SQL: `src/Modules/Copilot.Modules.<M>/Sql/<Schema>/<Tên>.sql`

```sql
-- copilot:query ListModelChoices :many
-- copilot:no-workspace connections the caller may use: own (user), the workspace's and the instance's (…)
SELECT DISTINCT c.owner_kind, c.name AS connection, coalesce(m.model, c.default_model) AS model, …
WHERE … c.workspace_id = @workspace_id … c.user_id = @user_id
```

- Dòng đầu bắt buộc: `-- copilot:query <Tên> :one|:many|:exec|:scalar`.
- Bảng có `workspace_id` mà câu không lọc theo nó → CodeGate `CPSQL010`; có lý do chính đáng thì thêm
  `-- copilot:no-workspace <lý do>`. Chỉ được đụng schema của module mình (`CPSQL020`).
- Schema mới / cột mới → migration `db/<schema>/<yyyyMMddHHmm>_<tên>.sql`; **không** `DROP TABLE/COLUMN` (`CPMIG001`).
  Timestamp phải duy nhất trên **mọi** thư mục `db/*` (trùng giờ với schema khác cũng là `CPMIG001`); xem `ls db/*/` trước khi đặt tên.

## 3. Hàm truy vấn: `Persistence/<Schema>Sql.cs` + record kết quả

```csharp
[SqlQuery("Llm/ListModelChoices.sql")]
public static partial Task<List<ModelChoiceRow>> ListModelChoicesAsync(this IReadSession db, Guid? workspaceId, Guid userId, CancellationToken ct);

public sealed record ModelChoiceRow(OwnerKind OwnerKind, string Connection, string Model, string Tier);   // một file một type
```

- Tham số C# `workspaceId` ↔ `@workspace_id` (camelCase ↔ snake_case); sai tên → lỗi build `CPSQL001`.
- Thứ tự tham số của record = thứ tự cột `SELECT`. Code sinh ra: `obj/Debug/net11.0/generated/…/LlmSql.Sql.g.cs`.
- `IReadSession` cho query (transaction chỉ đọc), `IWriteSession` cho command.

## 4. Nghiệp vụ: `Connections/ListMyModels.cs` — request + handler cùng file

```csharp
[Access(AccessKind.Authenticated)]
public sealed record ListMyModelsQuery(Guid? WorkspaceId) : IQuery<List<ModelChoiceRow>>;

public sealed class ListMyModelsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth)
    : IQueryHandler<ListMyModelsQuery, List<ModelChoiceRow>>
{
    public async ValueTask<List<ModelChoiceRow>> Handle(ListMyModelsQuery q, CancellationToken ct)
    {
        var userId = user.RequireUser();
        if (q.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        …
    }
}
```

- **Thiếu `[Access]` hoặc `[RequiresPermission]` → lỗi build `CPCQRS001`** (mặc định từ chối).
- Ghi dữ liệu → `ICommand<T>`: pipeline tự mở transaction, commit khi handler xong, rollback khi ném lỗi.
- Lỗi nghiệp vụ: ném `ValidationException` / `NotFoundException` / `ConflictException` (có `Reason`) — kênh gRPC tự
  đổi sang mã lỗi + `x-error-reason`.
- Không cần đăng ký DI: `CqrsGenerator` tự thêm handler vào `AddGeneratedHandlers()`.

## 5. Kênh: `src/Channels/Copilot.Channels.Connect/<Service>GrpcService.cs` — chỉ đổi kiểu

```csharp
public override async Task<V1.ListMyModelsResponse> ListMyModels(V1.ListMyModelsRequest r, ServerCallContext context)
{
    var rows = await mediator.Query(new ListMyModelsQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id")), context.CancellationToken);
    var response = new V1.ListMyModelsResponse();
    response.Models.AddRange(rows.Select(m => new V1.ModelChoice { Model = m.Model, Tier = m.Tier, … }));
    return response;
}
```

- Không đặt nghiệp vụ ở đây; endpoint/gRPC service chỉ được nằm trong `src/Channels`, `Server/Http`, `MafRunner` (`CPAPI001`).
- Parse id bằng `ProtoIds.Parse/ParseOptional` (sai định dạng → lỗi trường rõ ràng).
- JSON (`JsonSerializerContext`) chỉ cần khi dữ liệu đi ra ngoài proto: cột `jsonb`, tham số/kết quả tool, payload provider.
  Quên đăng ký kiểu → AOT báo lỗi `IL2026/IL3050` lúc build.

## 6. Giao diện: `web/apps/<chat|devtools>/src/…`

```tsx
const q = useQuery({ queryKey: ["my-models", ws], queryFn: () => api.providers.listMyModels({ workspaceId: ws }) });
```

- Client `api.*` sinh từ proto (`web/packages/client`), có kiểu đầy đủ.
- Mọi chuỗi hiển thị: `t("Tiếng Việt")` và thêm bản dịch vào `web/packages/ui/src/locales/en.ts`.
- Lỗi: `errorMessage(error)` + `<ErrorBox>`.

## 7. Kiểm trước khi đẩy lên

```bash
(cd proto && buf lint)
```
```bash
nice -n 19 dotnet build Copilot.slnx -m:1
```
```bash
nice -n 19 dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .
```
```bash
(cd web && npm run gen && node scripts/i18n-check.mjs && node node_modules/typescript/bin/tsc --noEmit -p apps/chat)
```

Thêm một kịch bản vào `tools/Copilot.Scenarios` cho hành vi mới (quyền, lỗi, dữ liệu) rồi mở PR: CI chạy toàn bộ
(build AOT, gate, kịch bản) trong khoảng 2–5 phút; merge vào `main` là lên prod (C-35).

| Lỗi | Nghĩa | Sửa |
|---|---|---|
| `CPCQRS001` | Command/Query thiếu quyền | thêm `[Access(…)]` hoặc `[RequiresPermission("…")]` |
| `CPSQL001` | tên tham số C# không khớp `@param` | đổi tên cho khớp (camelCase ↔ snake_case) |
| `CPSQL010` | quên lọc `workspace_id` | thêm điều kiện, hoặc `-- copilot:no-workspace <lý do>` |
| `CPSQL010` sau migration | thêm cột `workspace_id` vào bảng có sẵn làm mọi câu cũ trên bảng đó (kể cả câu của worker) bị gác | rà mọi `.sql` của bảng, thêm điều kiện hoặc marker |
| `CPCODE001/004` | có comment (C-52) / hàm > 40 dòng | bỏ comment, kiến thức ghi vào `cookbook/`; tách hàm |
| `CPSLN001` | csproj không có trong `Copilot.slnx` / slnx trỏ file không tồn tại | `dotnet sln Copilot.slnx add …` hoặc bỏ dòng thừa |
| `IL2026`, `IL3050` | dùng API không chạy được với AOT (reflection, JSON không source-gen) | dùng `JsonSerializerContext`, bỏ reflection |
| `CS1061` …`Types` | field proto tên `types` đụng lớp lồng `Types` của C# protobuf (sinh ra `Types_`) | đặt tên khác, ví dụ `item_types` |
| `RS0030` | API bị cấm (`DateTime.UtcNow`, `NpgsqlBatch`, …) | `IClock`, file `.sql` + `[SqlQuery]` |
