namespace ShareCircle.Application.DTOs.Borrowing;

public sealed record BorrowHandoverQr(string Token, DateTimeOffset ExpiresAt);
public sealed record RedeemBorrowHandoverQr(string Token);
