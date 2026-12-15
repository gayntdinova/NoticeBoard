using FluentResults;

namespace NoticeBoard.SharedCore.Errors;

public class AppError : Error
{
    public ErrorStatus Status { get; }

    public AppError(ErrorStatus status, string message) : base(message)
    {
        Status = status;
        Metadata["Error"] = this;
    }

    public static AppError Forbidden(string message = "Доступ запрещен") => new(ErrorStatus.Forbidden, message);
    public static AppError Conflict(string message = "Объект уже существует") => new(ErrorStatus.Conflict, message);
    public static AppError NotFound(string message = "Объект не найден") => new(ErrorStatus.NotFound, message);
    public static AppError UnprocessableContent(string message = "Некорректные данные") => new(ErrorStatus.UnprocessableContent, message);
}
