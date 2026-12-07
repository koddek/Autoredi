using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace Autoredi.Benchmarks.Services;

// --- Group A ---
[Autoredi(ServiceLifetime.Singleton, Group =  "GroupA", Priority =  100)]
public class GroupAService1;

[Autoredi(ServiceLifetime.Transient, Group =  "GroupA", Priority =  50)]
public class GroupAService2;

// --- Group B ---
[Autoredi(ServiceLifetime.Singleton, Group =  "GroupB")]
public class GroupBService1;

// --- Default Group ---
[Autoredi(ServiceLifetime.Transient)]
public class DefaultBenchmarkService;
