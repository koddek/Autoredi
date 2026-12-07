using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace Autoredi.Tests.Fixtures;

// ---- Firebase group ----

[Autoredi(ServiceLifetime.Singleton, Group = "Firebase", Priority = 100)]
public sealed class FirebaseConfig;

[Autoredi(ServiceLifetime.Transient, Group = "Firebase", Priority = 10)]
public sealed class FirebaseRepo;

[Autoredi(ServiceLifetime.Singleton, Group = "Firebase")]
public sealed class FirebaseLogger;

// ---- Account group ----

[Autoredi(ServiceLifetime.Scoped, Group = "Account")]
public sealed class AccountService;

// ---- Ungrouped ----

[Autoredi(ServiceLifetime.Transient)]
public sealed class DefaultService;

// ---- Priority tie-break: same priority, alphabetical by type name ----

[Autoredi(ServiceLifetime.Transient, Group = "PriorityTie", Priority = 5)]
public sealed class AlphaService;

[Autoredi(ServiceLifetime.Transient, Group = "PriorityTie", Priority = 5)]
public sealed class BetaService;

[Autoredi(ServiceLifetime.Transient, Group = "PriorityTie", Priority = 5)]
public sealed class GammaService;
