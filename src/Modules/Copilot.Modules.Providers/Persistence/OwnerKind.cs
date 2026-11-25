namespace Copilot.Modules.Providers.Persistence;

/// <summary>Who owns a connection's key (C-18); resolution order is User → Workspace → Instance.</summary>
public enum OwnerKind { Instance, Workspace, User }
