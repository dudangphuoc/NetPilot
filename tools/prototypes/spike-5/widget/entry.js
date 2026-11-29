import { createClient } from "@connectrpc/connect";
import { createGrpcWebTransport } from "@connectrpc/connect-web";
import { ChatService } from "./gen/copilot/v1/chat_pb.js";

export async function chat(baseUrl, agent, text, onEvent) {
  const client = createClient(ChatService, createGrpcWebTransport({ baseUrl }));
  for await (const r of client.stream({ agent, messages: [{ role: "user", text }] })) onEvent(r.event);
}
