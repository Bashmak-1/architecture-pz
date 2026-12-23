namespace ArchPZ.Domain.Common;

/// <summary>Порушення бізнес-інваріанта доменної моделі.</summary>
public sealed class DomainRuleException(string message) : Exception(message);
