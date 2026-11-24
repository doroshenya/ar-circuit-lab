package validation;

/** Ошибка сборки: код, сообщение ученику, элемент (или null). */
public record ValidationError(ValidationCode code, String message, String elementId) { }
