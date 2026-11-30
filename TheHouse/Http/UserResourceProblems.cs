using Microsoft.AspNetCore.Mvc;

namespace TheHouse.Http;

// NV-15/NV-17: mensajes en español para favoritos y visitas. El 404 no
// distingue entre recurso inexistente y ajeno (BOLA).
public static class UserResourceProblems
{
    public const string CodeItem = "thehouse.problem.code";

    public const string DetailItem = "thehouse.problem.detail";

    // NV-21 1.2.0: campo y categorías del contenido rechazado (422).
    public const string FieldItem = "thehouse.problem.field";

    public const string CategoriesItem = "thehouse.problem.categories";

    // NV-23 1.2.0: campos del perfil que faltan para calcular Smart Match (422).
    public const string MissingItem = "thehouse.problem.missing";

    // Agrega `code` y su `detail` si el endpoint lo indicó para este status.
    public static void ApplyCode(HttpContext context, ProblemDetails problem, int status)
    {
        if (status is 400 or 401 or 403 or 404 or 409 or 410 or 415 or 422 or 429 or 503 &&
            context.Items.TryGetValue(CodeItem, out var value) &&
            value is string code &&
            DetailFor(code) is { } detail)
        {
            problem.Extensions["code"] = code;
            problem.Detail = context.Items.TryGetValue(DetailItem, out var specific) && specific is string text
                ? text
                : detail;
        }

        if (status == 422 && context.Items.TryGetValue(FieldItem, out var field) && field is string name)
        {
            problem.Extensions["field"] = name;
            problem.Extensions["categories"] = context.Items.TryGetValue(CategoriesItem, out var categories) ? categories : Array.Empty<string>();
        }

        if (status == 422 && context.Items.TryGetValue(MissingItem, out var missing) && missing is not null)
        {
            problem.Extensions["missing"] = missing;
        }

        // NV-10 1.2.0: qué impide eliminar la cuenta (409 `deletion_blocked`).
        if (status == 409 && context.Items.TryGetValue(AccountEndpoint.BlockersItem, out var blockers) && blockers is not null)
        {
            problem.Extensions["blockers"] = blockers;
        }
    }

    public static bool IsFavorites(HttpContext context) =>
        context.Request.Path.StartsWithSegments(FavoritesEndpoint.BasePath, StringComparison.OrdinalIgnoreCase);

    public static bool IsVisits(HttpContext context) =>
        context.Request.Path.StartsWithSegments(VisitsEndpoint.BasePath, StringComparison.OrdinalIgnoreCase) ||
        context.Request.Path.StartsWithSegments(VisitsEndpoint.MinePath, StringComparison.OrdinalIgnoreCase);

    public static bool IsAdmin(HttpContext context) =>
        context.Request.Path.StartsWithSegments(AdminEndpoint.BasePath, StringComparison.OrdinalIgnoreCase) ||
        context.Request.Path.StartsWithSegments(AdminEndpoint.ReportsPath, StringComparison.OrdinalIgnoreCase);

    public static void NormalizeAdmin(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos de la solicitud no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "Esta acción requiere un rol administrativo.",
            404 => "El recurso no existe.",
            409 => "La solicitud entra en conflicto con el estado actual.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de solicitudes.",
            503 => "El servicio no está disponible temporalmente.",
            504 => "El servicio no respondió a tiempo.",
            _ => "No fue posible procesar la solicitud.",
        };
    }

    public static bool IsLandlord(HttpContext context) =>
        context.Request.Path.StartsWithSegments(LandlordEndpoint.BasePath, StringComparison.OrdinalIgnoreCase);

    public static void NormalizeLandlord(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos del arrendador, del edificio o del cuarto no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "Esta acción requiere activar el modo arrendador.",
            404 => "El recurso no existe.",
            409 => "La solicitud entra en conflicto con el estado actual.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de solicitudes del modo arrendador.",
            503 => "El modo arrendador no está disponible temporalmente.",
            504 => "El modo arrendador no respondió a tiempo.",
            _ => "No fue posible procesar la solicitud.",
        };
    }

    public static bool IsProfile(HttpContext context) =>
        context.Request.Path.StartsWithSegments(ProfileEndpoint.ProfilePath, StringComparison.OrdinalIgnoreCase) ||
        context.Request.Path.StartsWithSegments(ProfileEndpoint.UniversityPath, StringComparison.OrdinalIgnoreCase) ||
        context.Request.Path.StartsWithSegments(ProfileEndpoint.PreferencesPath, StringComparison.OrdinalIgnoreCase);

    public static void NormalizeProfile(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos del perfil o de las preferencias no son válidos.",
            401 => "Se requiere una sesión válida.",
            404 => "La universidad no existe.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de solicitudes del perfil.",
            503 => "El perfil no está disponible temporalmente.",
            504 => "El perfil no respondió a tiempo.",
            _ => "No fue posible procesar el perfil.",
        };
    }

    public static void NormalizeFavorites(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "El identificador de la propiedad o la paginación no son válidos.",
            401 => "Se requiere una sesión válida.",
            404 => "La propiedad no existe.",
            409 => "Se alcanzó el límite de favoritos.",
            429 => "Se superó el límite de solicitudes de favoritos.",
            503 => "Los favoritos no están disponibles temporalmente.",
            504 => "Los favoritos no respondieron a tiempo.",
            _ => "No fue posible procesar los favoritos.",
        };
    }

    public static void NormalizeVisits(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "La solicitud de visita no es válida.",
            401 => "Se requiere una sesión válida.",
            403 => "Esta acción requiere activar el modo arrendador.",
            404 => "La visita o la propiedad no existe.",
            409 => "La solicitud entra en conflicto con otra visita.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            422 => "El horario no cumple las reglas de visita.",
            429 => "Se superó el límite de solicitudes de visitas.",
            503 => "Las visitas no están disponibles temporalmente.",
            504 => "Las visitas no respondieron a tiempo.",
            _ => "No fue posible procesar la visita.",
        };
    }

    // NV-16: solicitudes y chat.
    public static void NormalizeMessaging(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos de la solicitud o del mensaje no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "Esta acción requiere activar el modo arrendador.",
            404 => "La solicitud, el cuarto o la conversación no existe.",
            409 => "La solicitud entra en conflicto con el estado actual.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            422 => "La solicitud no cumple las reglas de contacto.",
            429 => "Se superó el límite de solicitudes o mensajes.",
            503 => "Las solicitudes y el chat no están disponibles temporalmente.",
            504 => "Las solicitudes y el chat no respondieron a tiempo.",
            _ => "No fue posible procesar la solicitud.",
        };
    }

    // NV-18: convenios, código de cierre y Mi renta.
    public static void NormalizeRentals(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos del convenio o del código no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "Esta acción requiere activar el modo arrendador.",
            404 => "El convenio, la solicitud o la renta no existe.",
            409 => "La solicitud entra en conflicto con el estado actual del convenio.",
            410 => "El código ya no está disponible.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de solicitudes de convenios.",
            503 => "Los convenios no están disponibles temporalmente.",
            504 => "Los convenios no respondieron a tiempo.",
            _ => "No fue posible procesar el convenio.",
        };
    }

    // NV-20: bandeja de notificaciones.
    // NV-20 1.2.0: dispositivos para push.
    public static void NormalizeDevices(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "El token de FCM, la plataforma o los datos del dispositivo no son válidos.",
            401 => "Se requiere una sesión válida.",
            404 => "El dispositivo no existe.",
            409 => "Esta instalación ya está registrada en otra cuenta.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de registros de dispositivos.",
            503 => "Los dispositivos no están disponibles temporalmente.",
            _ => "No fue posible procesar el dispositivo.",
        };
    }

    public static void NormalizeNotifications(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los filtros o los datos de la notificación no son válidos.",
            401 => "Se requiere una sesión válida.",
            404 => "La notificación no existe.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de solicitudes de notificaciones.",
            503 => "Las notificaciones no están disponibles temporalmente.",
            504 => "Las notificaciones no respondieron a tiempo.",
            _ => "No fue posible procesar las notificaciones.",
        };
    }

    // NV-19: reseñas.
    public static void NormalizeReviews(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos de la reseña no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "No puedes calificar este cuarto.",
            404 => "El cuarto o la reseña no existe.",
            409 => "La reseña entra en conflicto con su estado actual.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de solicitudes de reseñas.",
            503 => "Las reseñas no están disponibles temporalmente.",
            504 => "Las reseñas no respondieron a tiempo.",
            _ => "No fue posible procesar la reseña.",
        };
    }

    // NV-13: fotos y documentos.
    public static void NormalizeMedia(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos del archivo no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "Esta acción requiere activar el modo arrendador o un rol de revisión.",
            404 => "La foto, el documento o el recurso no existe.",
            409 => "El archivo entra en conflicto con el estado actual.",
            413 => "El archivo supera el tamaño permitido.",
            415 => "El tipo de archivo no está admitido.",
            429 => "Se superó el límite de solicitudes de archivos.",
            503 => "Los archivos no están disponibles temporalmente.",
            504 => "Los archivos no respondieron a tiempo.",
            _ => "No fue posible procesar el archivo.",
        };
    }

    // NV-22: compañero de vivienda.
    public static void NormalizeRoommates(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "Los datos del perfil de compañero o los filtros no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "Activa tu perfil de compañero para ver a otros estudiantes.",
            404 => "El perfil de compañero no existe.",
            409 => "La solicitud entra en conflicto con el estado actual.",
            413 => "La solicitud supera el tamaño permitido.",
            415 => "El tipo de contenido no está admitido.",
            429 => "Se superó el límite de solicitudes de compañeros.",
            503 => "La búsqueda de compañero no está disponible temporalmente.",
            504 => "La búsqueda de compañero no respondió a tiempo.",
            _ => "No fue posible procesar la solicitud.",
        };
    }

    public static void NormalizeSmartMatch(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "La solicitud de Smart Match no es válida.",
            401 => "Se requiere una sesión válida.",
            404 => "El cuarto o la universidad no existe.",
            413 => "La solicitud es demasiado grande.",
            415 => "El cuerpo debe ser JSON.",
            422 => "El perfil no tiene los datos necesarios para calcular la compatibilidad.",
            429 => "Se superó el límite de consultas de Smart Match.",
            503 => "Smart Match no está disponible temporalmente.",
            504 => "Smart Match no respondió a tiempo.",
            _ => "No fue posible procesar la solicitud.",
        };
    }

    public static void NormalizeStats(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "El rango de fechas, el edificio o la paginación no son válidos.",
            401 => "Se requiere una sesión válida.",
            403 => "Esta acción requiere activar el modo arrendador.",
            404 => "El edificio no existe.",
            429 => "Se superó el límite de consultas de estadísticas.",
            503 => "Las estadísticas no están disponibles temporalmente.",
            504 => "Las estadísticas no respondieron a tiempo.",
            _ => "No fue posible procesar la solicitud.",
        };
    }

    public static void NormalizeAccount(ProblemDetails problem, int status)
    {
        problem.Title = ProblemResponses.TitleFor(status);
        problem.Detail = status switch
        {
            400 => "La solicitud no es válida: revisa la contraseña y la confirmación.",
            401 => "Se requiere una sesión válida.",
            403 => "La contraseña no es correcta.",
            409 => "No se puede completar la acción con el estado actual de la cuenta.",
            429 => "Se superó el límite de intentos; espera antes de volver a intentar.",
            503 => "El servicio no está disponible temporalmente.",
            _ => "No fue posible procesar la solicitud.",
        };
    }

    public static string? DetailFor(string code) => code switch
    {
        "password_mismatch" => "La contraseña no es correcta.",
        "mfa_already_enabled" => "La verificación en dos pasos ya está activa.",
        "mfa_not_enabled" => "La verificación en dos pasos no está activa o no hay una inscripción pendiente.",
        "mfa_setup_expired" => "La inscripción venció; vuelve a empezarla.",
        "mfa_code_invalid" => "El código no es correcto o ya se usó.",
        "mfa_token_invalid" => "El inicio de sesión venció; vuelve a iniciar sesión.",
        "mfa_required" => "Esta acción requiere iniciar sesión con verificación en dos pasos.",
        "mfa_required_for_staff" => "El staff no puede desactivar la verificación en dos pasos.",
        "mfa_locked" => "Demasiados códigos incorrectos; espera unos minutos.",
        "smart_match_profile_incomplete" => "Para calcular la compatibilidad indica tu universidad, tu presupuesto máximo, con quién quieres vivir y el tipo de lugar.",
        "content_rejected" => "El contenido no cumple las reglas de la comunidad; corrígelo e intenta de nuevo.",
        "moderation_unavailable" => "No pudimos revisar el contenido en este momento; intenta de nuevo en unos segundos.",
        "installation_conflict" => "Esta instalación ya está registrada en otra cuenta; cierra sesión en ella o reinstala la app.",
        "deletion_blocked" => "No se puede eliminar la cuenta todavía: termina tu renta activa o pide que te retiren el rol de staff.",
        "deletion_incomplete" => "No se pudo terminar de eliminar la cuenta; intenta de nuevo para completarla.",
        "legal_version_outdated" => "Hay una versión más reciente de los términos o del aviso de privacidad; acéptala para continuar.",
        "favorites_limit" => "Se alcanzó el máximo de 200 favoritos.",
        "visit_in_progress" => "Ya hay una solicitud de visita en proceso; intenta de nuevo.",
        "idempotency_key_reused" => "La Idempotency-Key ya se usó con otra solicitud.",
        "active_visit_for_property" => "Ya tienes una visita solicitada para esta propiedad.",
        "schedule_overlap" => "Ya tienes otra visita a menos de 60 minutos de ese horario.",
        "active_visits_limit" => "Alcanzaste el máximo de 5 visitas solicitadas.",
        "visit_state" => "La visita no se puede cambiar en su estado actual.",
        "visit_in_past" => "La visita ya pasó y no se puede cambiar.",
        "student_schedule_overlap" => "El nuevo horario choca con otra visita del estudiante.",
        "too_soon" => "La visita debe solicitarse con al menos 2 horas de anticipación.",
        "too_far" => "La visita no puede programarse a más de 60 días.",
        "not_quarter_hour" => "La hora debe ser múltiplo de 15 minutos.",
        "outside_hours" => "La visita debe estar entre 08:00 y 20:00 (hora de Ciudad de México).",
        "landlord_exists" => "La cuenta ya tiene el modo arrendador activo.",
        "account_suspended" => "La cuenta está suspendida.",
        "role_required" => "Esta acción requiere un rol administrativo.",
        "own_building" => "No puedes revisar un edificio propio.",
        "report_exists" => "Ya tienes un reporte abierto sobre ese objetivo.",
        "report_state" => "El reporte ya fue resuelto.",
        "user_state" => "La cuenta no se puede cambiar en su estado actual.",
        "role_not_granted" => "La cuenta no tenía ese rol.",
        "landlord_required" => "Esta acción requiere activar el modo arrendador.",
        "buildings_limit" => "Se alcanzó el máximo de 20 edificios.",
        "rooms_limit" => "Se alcanzó el máximo de cuartos (200 por edificio y 30 por piso).",
        "room_number_taken" => "Ya existe un cuarto con ese número en el edificio.",
        "building_in_review" => "El edificio está en revisión y no admite cambios.",
        "building_state" => "El edificio no se puede enviar a revisión en su estado actual.",
        "building_has_rented_rooms" => "No se puede borrar un edificio con cuartos rentados.",
        "room_rented" => "No se puede borrar un cuarto rentado.",
        "room_state" => "La acción no es válida en el estado actual del cuarto.",
        "version_conflict" => "Los datos cambiaron desde la última lectura; vuelve a cargarlos.",
        "publication_incomplete" => "Faltan pasos para enviar el edificio a revisión.",
        "own_room" => "No puedes enviar una solicitud ni calificar un cuarto propio.",
        "no_stay" => "Solo califica quien visitó o rentó el cuarto.",
        "roommate_profile_required" => "Activa tu perfil de compañero para ver a otros estudiantes.",
        "university_required" => "Elige tu universidad en tu perfil antes de buscar compañero.",
        "own_profile" => "No puedes contactarte a ti mismo.",
        "unsupported_media" => "El archivo no es una imagen JPEG, PNG o WebP, o un PDF, válido.",
        "image_too_large" => "La imagen supera los 40 megapíxeles.",
        "photos_limit" => "El cuarto ya tiene 4 fotos.",
        "storage_limit" => "Se alcanzó el espacio de 60 MB del arrendador.",
        "review_exists" => "Ya calificaste este cuarto; puedes editar tu reseña.",
        "review_locked" => "La reseña ya no se puede editar (pasaron 30 días).",
        "review_state" => "La reseña no se puede cambiar en su estado actual.",
        "active_request_exists" => "Ya tienes una solicitud activa para este cuarto.",
        "active_requests_limit" => "Alcanzaste el máximo de 10 solicitudes activas.",
        "request_in_progress" => "Ya hay una solicitud en proceso; intenta de nuevo.",
        "request_state" => "La solicitud no se puede cambiar en su estado actual.",
        "room_unavailable" => "El cuarto ya no está publicado.",
        "conversation_closed" => "La conversación está cerrada.",
        "participant_suspended" => "Una de las cuentas de la conversación está suspendida.",
        "agreement_open" => "El cuarto ya tiene un convenio pendiente o activo.",
        "agreement_state" => "El convenio no se puede cambiar en su estado actual.",
        "code_invalid" => "El código no es válido.",
        "code_expired" => "El código venció; pide al arrendador uno nuevo.",
        "code_used" => "El código ya se usó.",
        "too_many_attempts" => "Demasiados intentos con códigos; espera 15 minutos.",
        "no_active_rental" => "No tienes una renta activa.",
        _ => null,
    };
}
