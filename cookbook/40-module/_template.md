# Hxx — <Tên module>

> **Phase:** P? · **Tầng:** Kernel | Foundation | Core | Products | Channels · **Uses:** … · **Proto:** `xxx.proto` (`XxxService`) · **Schema DB:** `xxx`
> **Trạng thái spec:** khung | đầy đủ

## 1. Mục tiêu & phạm vi
Bảng năng lực theo phase (P1/P2/P3).

## 2. Khái niệm
Thuật ngữ riêng của module (liên kết [02 Thuật ngữ](../00-tong-quan/02-thuat-ngu.md)).

## 3. Dữ liệu
Bảng, cột chính, index, giữ bao lâu.

## 4. Trạng thái & quy tắc
State machine (nếu có) và luật `R1…Rn`.

## 5. Luồng chính
Từng bước, ai gọi gì.

## 6. Điểm mở rộng cung cấp cho runtime
`IToolSource`, `IToolMiddleware`, `IContextProvider`… module đăng ký gì.

## 7. API
RPC / endpoint, quyền cần.

## 8. Sự kiện
Phát / nghe (outbox) và sự kiện run (`Custom`).

## 9. Mã lỗi
`<MODULE>_<REASON>` — ý nghĩa — mã gRPC.

## 10. Kịch bản nghiệm thu
Kịch bản tích hợp + eval cần đạt.
