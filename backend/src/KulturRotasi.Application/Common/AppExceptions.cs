namespace KulturRotasi.Application.Common;

/// <summary>The requested item does not exist (or belongs to someone else). Becomes a 404 response.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>The request clashes with existing data, e.g. an e-mail that is already registered. Becomes a 409 response.</summary>
public sealed class ConflictException(string message) : Exception(message);
