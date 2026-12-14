namespace VetClinicSystem.Web.Models.DTOs;

/// <summary>
/// Servis katmanından dönen hata türlerini HTTP durum kodlarına ve arayüz mesajlarına
/// tutarlı biçimde eşlemek için kullanılır.
/// </summary>
public enum ServiceErrorType
{
    None = 0,
    Validation = 400,
    Unauthorized = 401,
    Forbidden = 403,
    NotFound = 404,
    Conflict = 409
}

/// <summary>
/// Veri döndürmeyen servis işlemlerinin standart sonuç zarfıdır.
/// </summary>
public class ServiceResult
{
    public bool Succeeded { get; protected set; }
    public ServiceErrorType ErrorType { get; protected set; } = ServiceErrorType.None;
    public string Message { get; protected set; } = string.Empty;

    public static ServiceResult Ok(string message = "") =>
        new() { Succeeded = true, ErrorType = ServiceErrorType.None, Message = message };

    public static ServiceResult Fail(ServiceErrorType errorType, string message) =>
        new() { Succeeded = false, ErrorType = errorType, Message = message };

    public static ServiceResult Validation(string message) => Fail(ServiceErrorType.Validation, message);
    public static ServiceResult Forbidden(string message = "Bu işlem veya kayıt üzerinde yetkiniz bulunmamaktadır.") => Fail(ServiceErrorType.Forbidden, message);
    public static ServiceResult NotFound(string message = "İstenen kayıt bulunamadı.") => Fail(ServiceErrorType.NotFound, message);
    public static ServiceResult Conflict(string message) => Fail(ServiceErrorType.Conflict, message);
}

/// <summary>
/// Veri döndüren servis işlemlerinin standart sonuç zarfıdır.
/// </summary>
public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private set; }

    public static ServiceResult<T> Ok(T data, string message = "") =>
        new() { Succeeded = true, ErrorType = ServiceErrorType.None, Message = message, Data = data };

    public new static ServiceResult<T> Fail(ServiceErrorType errorType, string message) =>
        new() { Succeeded = false, ErrorType = errorType, Message = message };

    public static ServiceResult<T> Fail(ServiceErrorType errorType, string message, T? data) =>
        new() { Succeeded = false, ErrorType = errorType, Message = message, Data = data };

    public new static ServiceResult<T> Validation(string message) => Fail(ServiceErrorType.Validation, message);
    public new static ServiceResult<T> Forbidden(string message = "Bu işlem veya kayıt üzerinde yetkiniz bulunmamaktadır.") => Fail(ServiceErrorType.Forbidden, message);
    public new static ServiceResult<T> NotFound(string message = "İstenen kayıt bulunamadı.") => Fail(ServiceErrorType.NotFound, message);
    public new static ServiceResult<T> Conflict(string message) => Fail(ServiceErrorType.Conflict, message);
}
