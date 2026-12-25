using System.Globalization;

namespace Ventoy2026.Core.Localization;

public enum AppLanguage
{
    Spanish,
    English
}

public sealed class LocalizationService
{
    public AppLanguage CurrentLanguage { get; private set; }
    public string CurrentLocaleCode { get; private set; }
    private readonly Dictionary<string, TranslationPack> _packs = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<TranslationPack> AvailablePacks =>
        _packs.Values
            .OrderBy(p => p.Format == TranslationPackFormat.BuiltIn ? 0 : 1)
            .ThenBy(p => p.LocaleCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public LocalizationService(AppLanguage? initialLanguage = null, string? translationsDirectory = null)
    {
        RegisterBuiltInPacks();
        ReloadExternalPacks(translationsDirectory);

        CurrentLanguage = initialLanguage ?? DetectSystemLanguage();
        CurrentLocaleCode = CurrentLanguage == AppLanguage.Spanish ? "es-ES" : "en-GB";
    }

    private void RegisterBuiltInPacks()
    {
        _packs["es-ES"] = new TranslationPack(
            "es-ES", "Español (España)", "CroketWorld", "2026.8", "en-GB",
            TranslationPackFormat.BuiltIn, null, Spanish);
        _packs["en-GB"] = new TranslationPack(
            "en-GB", "English (UK)", "CroketWorld", "2026.8", "es-ES",
            TranslationPackFormat.BuiltIn, null, English);
    }

    public int ReloadExternalPacks(string? directory = null)
    {
        var loaded = 0;
        foreach (var pack in TranslationLoader.DiscoverPacks(directory))
        {
            _packs[pack.LocaleCode] = pack;
            loaded++;
        }
        return loaded;
    }

    public TranslationPack ImportExternalPack(string sourceFilePath, string? targetDirectory = null)
    {
        var pack = TranslationLoader.LoadFromFile(sourceFilePath)
            ?? throw new FileNotFoundException($"Translation file not found: {sourceFilePath}");

        var dir = targetDirectory ?? TranslationLoader.GetDefaultTranslationsDirectory();
        Directory.CreateDirectory(dir);
        var ext = Path.GetExtension(sourceFilePath).ToUpperInvariant();
        if (ext is not (".JSON" or ".CRKWTRANSLATION"))
            ext = ".crkwtranslation";
        else
            ext = ext == ".JSON" ? ".json" : ".crkwtranslation";

        var destPath = Path.Combine(dir, $"{pack.LocaleCode}{ext}");
        File.Copy(sourceFilePath, destPath, overwrite: true);

        var stored = pack with { SourceFilePath = destPath };
        _packs[stored.LocaleCode] = stored;
        return stored;
    }

    public string ExportPack(string localeCode, string outputPath)
    {
        if (!_packs.TryGetValue(localeCode, out var pack))
            throw new KeyNotFoundException($"Unknown locale '{localeCode}'.");

        var ext = Path.GetExtension(outputPath).ToUpperInvariant();
        var serialized = ext == ".JSON"
            ? TranslationLoader.SerializeToJson(pack)
            : TranslationLoader.SerializeToCrkwTranslation(pack);

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(outputPath, serialized);
        return outputPath;
    }

    public static AppLanguage DetectSystemLanguage()
    {
        var iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return iso.Equals("es", StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.Spanish
            : AppLanguage.English;
    }

    public void SetLanguage(AppLanguage language)
    {
        CurrentLanguage = language;
        CurrentLocaleCode = language == AppLanguage.Spanish ? "es-ES" : "en-GB";
    }

    public bool TrySetLanguage(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        var norm = code.Trim();

        if (_packs.TryGetValue(norm, out var exact))
        {
            CurrentLocaleCode = exact.LocaleCode;
            CurrentLanguage = exact.LocaleCode.StartsWith("es", StringComparison.OrdinalIgnoreCase)
                ? AppLanguage.Spanish
                : AppLanguage.English;
            return true;
        }

        var upper = norm.ToUpperInvariant();
        if (upper is "ES" or "ES-ES" or "SPANISH" or "ESPAÑOL")
        {
            SetLanguage(AppLanguage.Spanish);
            return true;
        }
        if (upper is "EN" or "EN-US" or "EN-GB" or "ENGLISH" or "INGLÉS")
        {
            SetLanguage(AppLanguage.English);
            return true;
        }

        var prefixMatch = _packs.Values.FirstOrDefault(p =>
            p.LocaleCode.StartsWith(upper, StringComparison.OrdinalIgnoreCase));
        if (prefixMatch is not null)
        {
            CurrentLocaleCode = prefixMatch.LocaleCode;
            CurrentLanguage = prefixMatch.FallbackLocale.StartsWith("es", StringComparison.OrdinalIgnoreCase)
                ? AppLanguage.Spanish
                : AppLanguage.English;
            return true;
        }

        return false;
    }

    public string T(string key, params object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string? template = null;

        if (_packs.TryGetValue(CurrentLocaleCode, out var activePack))
        {
            if (activePack.Strings.TryGetValue(key, out var val))
            {
                template = val;
            }
            else if (_packs.TryGetValue(activePack.FallbackLocale, out var fbPack) &&
                     fbPack.Strings.TryGetValue(key, out var fbVal))
            {
                template = fbVal;
            }
        }

        if (template is null)
        {
            var table = CurrentLanguage == AppLanguage.Spanish ? Spanish : English;
            template = table.TryGetValue(key, out var val)
                ? val
                : English.TryGetValue(key, out var fallback) ? fallback : key;
        }

        return args.Length > 0 ? string.Format(CultureInfo.InvariantCulture, template, args) : template;
    }

    private static readonly Dictionary<string, string> Spanish = new(StringComparer.Ordinal)
    {
        ["app.title"] = "Ventoy 2026 by CroketWorld",
        ["app.url"] = "https://croket.tech",
        ["app.subtitle"] = "Consola multiplataforma Windows & Linux (.NET 11)",

        ["menu.main.header"] = "MENÚ PRINCIPAL",
        ["menu.main.install"] = "Instalar",
        ["menu.main.update"] = "Actualizar",
        ["menu.main.images"] = "Imágenes ISO y orden del menú de arranque",
        ["menu.main.unattended"] = "Instalaciones desatendidas (auto_install)",
        ["menu.main.catalog"] = "Descargar ISOs oficiales (repositorios)",
        ["menu.main.repair"] = "ISO de reparación IT & Soporte (croket.tech)",
        ["menu.main.language"] = "Idioma (.json / .crkwtranslation)",
        ["menu.main.help"] = "Ayuda",
        ["menu.main.exit"] = "Salir",
        ["menu.prompt"] = "Selecciona una opción",
        ["menu.back"] = "Volver atrás",
        ["menu.refresh"] = "Refrescar lista de pendrives",
        ["menu.invalid"] = "Opción no válida. Inténtalo de nuevo.",
        ["menu.press_key"] = "Pulsa Enter para continuar...",
        ["menu.bye"] = "Saliendo de Ventoy 2026. ¡Hasta pronto!",

        ["lang.header"] = "SELECCIONAR IDIOMA",
        ["lang.es"] = "Español",
        ["lang.en"] = "English",
        ["lang.changed"] = "Idioma cambiado a Español.",

        ["drive.installed_tag"] = "instalado",
        ["drive.none_found"] = "No se detectaron pendrives USB conectados.",
        ["drive.none_installed"] = "No se detectó ningún pendrive con Ventoy instalado.",
        ["drive.detection_failed"] = "No se han podido leer los pendrives: {0}",
        ["drive.changed"] = "{0} ya no es el pendrive que elegiste. No se ha escrito nada. Vuelve a elegirlo.",
        ["drive.unidentified"] = "{0} no da un identificador propio, así que no se puede comprobar que sea el que elegiste. No se ha escrito nada.",
        ["drive.no_serial"] = "{0} no da número de serie. Indica también su modelo y su tamaño con --hardware-model y --hardware-size. No se ha escrito nada.",
        ["drive.no_unique_id"] = "{0} no da identificador único, solo número de serie. Indica también su modelo y su tamaño con --hardware-model y --hardware-size. No se ha escrito nada.",
        ["drive.scanning"] = "Escaneando pendrives conectados...",

        ["update.header"] = "ACTUALIZAR VENTOY",
        ["update.select_hint"] = "Selecciona el pendrive con Ventoy que deseas actualizar:",
        ["update.all"] = "Actualizar todos",
        ["update.running"] = "Actualizando Ventoy en {0}...",
        ["update.running_all"] = "Actualizando {0} pendrives con Ventoy ({1}/{2}): {3}",
        ["update.success"] = "Actualización completada correctamente en {0}. Los archivos ISO se conservan intactos.",
        ["update.all_success"] = "Todos los pendrives ({0}) han sido actualizados correctamente.",
        ["update.failed"] = "Error al actualizar {0}: {1}",

        ["install.step1.header"] = "INSTALAR VENTOY — PASO 1/7: SELECCIONAR PENDRIVE",
        ["install.step2.header"] = "INSTALAR VENTOY — PASO 2/7: TIPO DE PARTICIÓN",
        ["install.step3.header"] = "INSTALAR VENTOY — PASO 3/7: FORMATO DE DISCO",
        ["install.step4.header"] = "INSTALAR VENTOY — PASO 4/7: TAMAÑO DE CLUSTER",
        ["install.step5.header"] = "INSTALAR VENTOY — PASO 5/7: PRESERVAR ESPACIO AL FINAL DEL DISCO",
        ["install.step6.header"] = "INSTALAR VENTOY — PASO 6/7: ALINEACIÓN DE PARTICIÓN",
        ["install.step7.header"] = "INSTALAR VENTOY — PASO 7/7: RESUMEN Y CONFIRMACIÓN",

        ["install.default_tag"] = "por defecto",
        ["install.cluster.default"] = "Por defecto",
        ["install.reserve.prompt"] = "¿Preservar algo de espacio al final del disco? (Y/N) [N]",
        ["install.reserve.size_prompt"] = "Introduce el tamaño a preservar (ej. 1gb, 512mb) o escribe '0' para volver",
        ["install.reserve.invalid"] = "Formato no válido. Usa valores como '1gb' o '512mb'.",
        ["install.reserve.too_large"] = "El espacio reservado excede la capacidad disponible del pendrive ({0}).",
        ["install.reserve.none"] = "No (0 MB)",

        ["install.align4k.prompt"] = "¿Alinear partición con 4KB? (Y/N) [Y]",
        ["install.yes"] = "Sí",
        ["install.no"] = "No",

        ["install.summary.drive"] = "Pendrive",
        ["install.summary.partition"] = "Tipo de partición",
        ["install.summary.fs"] = "Sistema de archivos",
        ["install.summary.cluster"] = "Tamaño de cluster",
        ["install.summary.reserve"] = "Espacio reservado al final",
        ["install.summary.align4k"] = "Alinear partición con 4KB",
        ["install.summary.action_install"] = "Iniciar instalación",

        ["install.confirm1"] = "ATENCIÓN: Se borrarán TODOS los datos de {0}. ¿Deseas continuar? (Y/N) [N]",
        ["install.confirm2"] = "SEGUNDA CONFIRMACIÓN: Esta acción destruirá todas las particiones de {0}. ¿Estás completamente seguro? (Y/N) [N]",
        ["install.confirm_no_serial"] = "Este pendrive no se puede identificar del todo: {0} ({1}, {2}) no da número de serie. Si hay otro igual conectado, desconéctalo antes de seguir. ¿Seguro que es este?",
        ["install.cancelled"] = "Instalación cancelada por el usuario.",
        ["install.unsupported.fs"] = "Windows no puede preparar el pendrive con ese sistema de archivos. Usa exFAT, NTFS, FAT32 o UDF.",
        ["install.unsupported.cluster"] = "Ese tamaño de clúster no se puede aplicar en este sistema con ese formato. Usa el tamaño por defecto.",
        ["install.unsupported.align"] = "Ventoy siempre alinea las particiones a 4 KB: no se puede desactivar.",
        ["install.unsupported.label"] = "En Windows, el instalador de Ventoy siempre pone la etiqueta «Ventoy». Puedes cambiarla después en el Explorador.",
        ["install.invalid.label"] = "La etiqueta puede tener hasta 11 letras sin acentos, números, guiones y guiones bajos, sin espacios.",
        ["install.missing_tool"] = "Falta el programa {0}, necesario para ese formato. Instálalo y vuelve a intentarlo. No se ha escrito nada.",
        ["install.package_incomplete"] = "La carpeta {0} no tiene la versión oficial de Ventoy completa (falta {1}). Descárgala de https://www.ventoy.net, descomprímela e indica su carpeta en la variable VENTOY_HOME.",
        ["install.croket_menu_incomplete"] = "La carpeta {0} no tiene el menú de arranque de CroketWorld completo (falta {1}). Usa --boot-menu official o indica la carpeta correcta en la variable VENTOY_HOME.",
        ["install.needs_admin"] = "Hacen falta permisos de administrador. Abre la aplicación como administrador y vuelve a intentarlo.",
        ["protection.blocks"] = "El «Acceso controlado a carpetas» de Windows está activado y bloquearía a Ventoy a mitad de la instalación: el pendrive se quedaría sin particiones. No se ha escrito nada.",
        ["protection.how_to_allow"] = "Para permitir solo este programa:\n1. Abre Seguridad de Windows y entra en «Protección contra virus y amenazas».\n2. Pulsa «Administrar la protección contra ransomware» y luego «Permitir una aplicación a través de Acceso controlado a carpetas».\n3. Pulsa «Agregar una aplicación permitida», «Examinar todas las aplicaciones» y elige:\n{0}\nNo hace falta desactivar la protección. Si el equipo es de una empresa, pídeselo a quien lo administra.",
        ["protection.unknown"] = "No se ha podido comprobar si Windows va a bloquear a Ventoy. Si lo bloquea a mitad, el pendrive se quedará sin particiones. No se ha escrito nada todavía.",
        ["protection.other_antivirus"] = "Tienes otro antivirus activo ({0}) y no se puede comprobar si bloqueará a Ventoy. Si lo bloquea a mitad, el pendrive se quedará sin particiones. Mira antes si tiene una protección contra ransomware o de discos. No se ha escrito nada todavía.",
        ["protection.audit"] = "El «Acceso controlado a carpetas» está en modo auditoría: lo apunta, pero no bloquea.",
        ["protection.continue"] = "¿Continuar de todas formas? (Y/N) [N]",
        ["protection.continue_window"] = "¿Continuar de todas formas?",
        ["protection.flag_hint"] = "Para continuar de todas formas, añade --accept-protection-risk.",
        ["failure.denied"] = "Windows no ha dejado escribir en el pendrive (error {0}). Casi siempre es el «Acceso controlado a carpetas» de Windows u otro antivirus.",
        ["failure.write_protected"] = "El pendrive está protegido contra escritura (error {0}). Si tiene una pestaña de bloqueo, muévela.",
        ["failure.in_use"] = "Otro programa está usando el pendrive. Cierra las ventanas y los programas que lo tengan abierto y vuelve a intentarlo.",
        ["failure.unplugged"] = "El pendrive ha dejado de responder (error {0}). Conéctalo directamente al equipo, en otro puerto, y vuelve a intentarlo.",
        ["failure.write_error"] = "Windows ha dado el error {0} al escribir en el pendrive.",
        ["failure.no_partitions"] = "ATENCIÓN: el pendrive puede haber quedado sin particiones y sin los archivos que tenía.\nPara recuperarlo:\n1. Resuelve la causa del fallo.\n2. Desconéctalo y vuelve a conectarlo.\n3. Instala Ventoy otra vez en él.\nPara usarlo como un pendrive normal, crea un volumen nuevo en Administración de discos (Windows + X) o en el programa de discos de Linux. Comprueba antes que es el disco correcto.\nSi necesitas los archivos que tenía, no escribas nada más en él.",
        ["failure.update_unfinished"] = "ATENCIÓN: la actualización puede haberse quedado a medias y el pendrive puede no arrancar.\nNo lo formatees todavía. Si ves tus archivos, cópialos en otro sitio. Después resuelve la causa del fallo y vuelve a actualizar.",
        ["install.exit_code"] = "el instalador de Ventoy ha terminado con el código {0}",
        ["install.format_failed"] = "Ventoy está instalado, pero {0} no ha podido dar el formato elegido: {1}",
        ["install.no_interrupt"] = "Se está escribiendo en el pendrive. No se puede interrumpir sin estropearlo: espera a que termine.",
        ["install.wait"] = "Hay una operación en marcha. Espera a que termine para cerrar.",
        ["install.press_enter"] = "Pulsa Intro para continuar, o 0 para volver",
        ["install.cluster.only_default"] = "Con este formato y en este sistema, Ventoy elige el tamaño de clúster.",
        ["install.running"] = "Instalando Ventoy en {0}...",
        ["install.success"] = "¡Ventoy se ha instalado correctamente en {0}!",
        ["install.failed"] = "Error durante la instalación en {0}: {1}",

        ["progress.initializing"] = "Preparando backend de Ventoy...",
        ["progress.unmounting"] = "Desmontando volúmenes del dispositivo...",
        ["progress.partitioning"] = "Creando tabla de particiones ({0})...",
        ["progress.formatting"] = "Formateando partición principal ({0})...",
        ["progress.writing_boot"] = "Escribiendo cargador GRUB2 y partición VTOYEFI...",
        ["progress.aligning"] = "Verificando alineación 4KB y firma de disco...",
        ["progress.syncing"] = "Sincronizando caché de disco...",
        ["progress.completed"] = "Operación finalizada.",
        ["progress.writing"] = "Escribiendo en el pendrive...",
        ["progress.partitions"] = "Creando las particiones...",
        ["progress.data_partition"] = "Dando formato a la partición de datos...",

        ["images.select_drive.header"] = "IMÁGENES Y MENÚ DE ARRANQUE — SELECCIONAR PENDRIVE",
        ["images.select_drive.hint"] = "Selecciona el pendrive con Ventoy que deseas gestionar:",
        ["images.hub.header"] = "GESTIÓN DE IMÁGENES Y MENÚ — {0}",
        ["images.hub.list"] = "Ver imágenes instaladas y orden actual",
        ["images.hub.add"] = "Añadir archivo de imagen (.iso, .wim, .img, .vhd, .vhdx, .efi)",
        ["images.hub.order"] = "Configurar orden de carga del menú de Ventoy",
        ["images.hub.remove"] = "Eliminar archivo de imagen del pendrive",
        ["images.hub.json"] = "Ver archivo /ventoy/ventoy.json generado",
        ["images.list.header"] = "IMÁGENES EN {0} (ORDEN DE CARGA)",
        ["images.list.empty"] = "No hay archivos de imagen en este pendrive todavía.",
        ["images.list.default_tag"] = "POR DEFECTO",
        ["images.add.header"] = "AÑADIR IMAGEN A {0}",
        ["images.add.path_prompt"] = "Ruta local del archivo de imagen (.iso, .wim, .img, .vhd, .vhdx, .efi) o '0' para volver",
        ["images.add.folder_prompt"] = "Subcarpeta destino en el pendrive (Enter = raíz '/', ej. ISO)",
        ["images.add.alias_prompt"] = "Nombre personalizado en el menú de Ventoy (opcional, Enter para omitir)",
        ["images.add.running"] = "Copiando imagen a {0}...",
        ["images.add.success"] = "Imagen {0} añadida correctamente a {1} y registrada en /ventoy/ventoy.json.",
        ["images.progress.copying"] = "Copiando {0} ({1})...",
        ["images.progress.updating_json"] = "Actualizando /ventoy/ventoy.json...",
        ["images.remove.header"] = "ELIMINAR IMAGEN DE {0}",
        ["images.remove.confirm"] = "¿Seguro que deseas eliminar '{0}' del pendrive? (Y/N) [N]",
        ["images.remove.cancelled"] = "Eliminación cancelada.",
        ["images.remove.success"] = "Imagen '{0}' eliminada del pendrive y del orden de arranque.",
        ["images.error.unsupported_ext"] = "Extensión no compatible. Formatos soportados por Ventoy: {0}",
        ["images.error.file_not_found"] = "No se encontró el archivo '{0}'.",
        ["images.error.not_mounted"] = "La partición de datos de {0} no está montada. Móntala antes de gestionar imágenes.",
        ["images.error.no_space"] = "Espacio insuficiente en el pendrive (requerido: {0}, libre: {1}).",
        ["images.error.invalid_path"] = "Ruta de imagen no válida: '{0}'.",

        ["menu_order.header"] = "ORDEN DE CARGA DEL MENÚ DE VENTOY — {0}",
        ["menu_order.settings_line"] = "Vista: {0} | Timeout: {1} | Por defecto: {2}",
        ["menu_order.mode_list"] = "Lista (ListView)",
        ["menu_order.mode_tree"] = "Árbol (TreeView)",
        ["menu_order.timeout_disabled"] = "Desactivado",
        ["menu_order.default_first"] = "Primera imagen",
        ["menu_order.action_up"] = "Subir una posición (↑)",
        ["menu_order.action_down"] = "Bajar una posición (↓)",
        ["menu_order.action_top"] = "Mover al inicio (#1)",
        ["menu_order.action_default"] = "Marcar como imagen de arranque por defecto",
        ["menu_order.action_alias"] = "Cambiar nombre/alias en el menú",
        ["menu_order.action_timeout"] = "Configurar tiempo de espera automático (segundos)",
        ["menu_order.action_mode"] = "Alternar vista del menú (Lista / Árbol)",
        ["menu_order.action_save"] = "Guardar cambios en /ventoy/ventoy.json",
        ["menu_order.pick_image"] = "Número de imagen a mover/editar",
        ["menu_order.timeout_prompt"] = "Segundos de auto-arranque (0 = desactivar)",
        ["menu_order.alias_prompt"] = "Nuevo alias para {0} (vacío para quitar alias)",
        ["menu_order.saved"] = "Configuración de orden y menú guardada en {0}/ventoy/ventoy.json.",
        ["menu_order.json_header"] = "VISTA PREVIA DE /ventoy/ventoy.json — {0}",

        ["unattended.header"] = "INSTALACIONES DESATENDIDAS (AUTO_INSTALL) — {0}",
        ["unattended.hub.list"] = "Ver perfiles desatendidos asignados",
        ["unattended.hub.create"] = "Crear y asignar perfil desatendido a una imagen ISO",
        ["unattended.hub.remove"] = "Eliminar asignación desatendida",
        ["unattended.empty"] = "No hay scripts de instalación desatendida configurados en este pendrive.",
        ["unattended.pick_iso"] = "Selecciona la imagen ISO a la que vincular el script desatendido:",
        ["unattended.pick_os"] = "Selecciona el sistema operativo de la plantilla:",
        ["unattended.prompt_host"] = "Nombre del equipo (hostname) [CROKET-PC]",
        ["unattended.prompt_user"] = "Usuario administrador [croket]",
        ["unattended.prompt_pass"] = "Contraseña inicial [Intro: generar una aleatoria]",
        ["unattended.generated_password"] = "Contraseña generada: {0}\n  Apúntala: no se volverá a mostrar.",
        ["unattended.error.known_password"] = "Esa contraseña es pública. Elige otra o déjala vacía para generar una aleatoria.",
        ["unattended.prompt_locale"] = "Idioma / Locale (ej. es-ES, en-GB) [es-ES]",
        ["unattended.prompt_kb"] = "Distribución de teclado (ej. es, gb, us) [es]",
        ["unattended.prompt_key"] = "Clave de producto Windows (opcional, Enter para omitir)",
        ["unattended.prompt_bypass"] = "¿Omitir requisitos TPM/SecureBoot/RAM en Windows 11? (Y/N) [Y]",
        ["unattended.prompt_ssh"] = "¿Activar servidor OpenSSH automáticamente? (Y/N) [Y]",
        ["unattended.created"] = "Plantilla '{0}' generada y vinculada a '{1}' en /ventoy/ventoy.json (auto_install).",
        ["unattended.removed"] = "Instalación desatendida eliminada para '{0}'.",
        ["unattended.not_found"] = "No existe ninguna asignación auto_install para '{0}'.",

        ["catalog.header"] = "DESCARGAR IMÁGENES ISO OFICIALES — {0}",
        ["catalog.downloading"] = "Descargando {0} ({1}/{2})...",
        ["unattended.invalid.host"] = "El nombre del equipo solo puede tener letras sin acentos, números y guiones; en Windows, hasta 15.",
        ["unattended.invalid.user"] = "El nombre de usuario no es válido. En Linux: minúsculas sin acentos, números, guiones y guiones bajos.",
        ["unattended.invalid.password"] = "La contraseña tiene caracteres que no se pueden escribir en el instalador.",
        ["unattended.invalid.locale"] = "El idioma se escribe como es-ES o en-GB.",
        ["unattended.invalid.keyboard"] = "El teclado se escribe como es, gb o us.",
        ["unattended.invalid.timezone"] = "No se conoce esa zona horaria. Ejemplo: Europe/Madrid.",
        ["unattended.erases_disk"] = "Al arrancar esa imagen, la instalación puede borrar el disco del equipo sin preguntar.",
        ["config.unreadable"] = "No se puede leer {0}. No se ha cambiado nada. Corrige o quita el archivo y vuelve a intentarlo. Detalle: {1}",
        ["catalog.preview"] = "Se descargaría {0} y se comprobaría su SHA-256.",
        ["catalog.no_space"] = "No cabe {0}: hacen falta {1} MB y quedan {2} MB libres.",
        ["catalog.download_failed"] = "No se ha podido descargar {0}: {1}",
        ["catalog.completed"] = "{0} imagen(es) oficial(es) descargadas e insertadas en el orden de {1}.",
        ["catalog.pick_ids"] = "Introduce los números separados por coma en el orden deseado (ej. 1,3,2) o 0 para volver",
        ["catalog.pick_pos"] = "Posición de inserción en el menú Ventoy: 1=Al inicio (#1), 2=Al final [2]",
        ["repair.header"] = "ISO DE REPARACIÓN IT (FASE 8) Y SOPORTE BOOTABLE (FASE 7) — {0}",
        ["repair.install_it"] = "Instalar ISO de reparación y mantenimiento IT de serie (CroketWorld-IT-Repair-2026.iso)",
        ["repair.install_support"] = "Instalar ISO bootable de Soporte (.NET 11 -> support.croket.tech, tecla F8 en Ventoy)",
        ["lang.import_prompt"] = "Ruta de archivo .json o .crkwtranslation a importar (o 0 para volver)",
        ["lang.imported"] = "Paquete de idioma '{0}' ({1}) importado y activado.",

        ["help.header"] = "GUÍA DE USO Y COMANDOS CLI",
        ["help.body"] = """
Ventoy 2026 by CroketWorld permite instalar/actualizar Ventoy, copiar archivos de imagen y configurar el orden de carga del menú de Ventoy en Windows y Linux.

MODO INTERACTIVO:
  Ejecuta 'ventoy2026' sin parámetros para abrir el asistente paso a paso con soporte de refresco de pendrives, gestión de imágenes, orden de carga y barra de progreso a color.

COMANDOS DE LÍNEA DE ARGUMENTOS:
  ventoy2026 list [--installed-only] [--json]
      Lista los pendrives USB detectados y muestra si tienen Ventoy instalado.

  ventoy2026 install --drive <E:|/dev/sdb> [opciones]
      Instala Ventoy en el pendrive especificado.
      Opciones:
        --partition <mbr|gpt>           Tipo de partición (por defecto: mbr)
        --boot-menu <official|croketworld>  Menú de arranque, también en update (por defecto: official)
        --fs <exfat|ntfs|fat32|udf|...> Sistema de archivos (por defecto: exfat)
        --cluster <default|2kb..32mb>   Tamaño de clúster; solo en Linux con exFAT, NTFS o FAT32
        --reserve <1gb|512mb>           Espacio reservado al final del disco
        --label <nombre>                Etiqueta del volumen; solo en Linux (por defecto: Ventoy)
        --hardware-id <id>              Escribir solo si el pendrive tiene este identificador (sale en list --json y, en Linux, en list)
        --hardware-model <modelo>       Modelo del pendrive; hace falta si no da identificador único o número de serie
        --hardware-size <bytes>         Tamaño del pendrive en bytes; hace falta si no da identificador único o número de serie
        --accept-protection-risk        Seguir sin saber si Windows u otro antivirus lo bloqueará, también en update
        --yes                           Confirmar sin preguntas interactivas
        --dry-run                       Simular el proceso sin escribir en disco
        --json-progress                 Emitir progreso en JSON (para UI externa/WinForms)

  ventoy2026 update --drive <E:|/dev/sdb> [--yes] [--dry-run] [--json-progress]
      Actualiza Ventoy de forma segura conservando tus archivos ISO.

  ventoy2026 update --all [--yes] [--dry-run] [--json-progress]
      Actualiza todos los pendrives conectados que ya tengan Ventoy instalado.

  ventoy2026 images list --drive <E:|/dev/sdb> [--json]
      Lista las imágenes (.iso/.wim/.img/.vhd/.vhdx/.efi) en su orden de carga actual.

  ventoy2026 images add --drive <E:|/dev/sdb> --file <ruta.iso> [--folder ISO] [--alias "Nombre"] [--dry-run] [--json-progress]
      Copia una imagen arrancable al pendrive y la registra en /ventoy/ventoy.json.

  ventoy2026 images remove --drive <E:|/dev/sdb> --image </archivo.iso> [--yes] [--dry-run]
      Elimina una imagen del pendrive y la retira del menú de arranque.

  ventoy2026 menu show --drive <E:|/dev/sdb> [--json]
      Muestra la configuración actual de orden y menú (/ventoy/ventoy.json).

  ventoy2026 menu order --drive <E:|/dev/sdb> --images "/win11.iso,/ubuntu.iso" [--default "/win11.iso"] [--timeout 10] [--mode list|tree]
      Establece el orden exacto de carga, imagen por defecto y tiempo de espera del menú de Ventoy.

  ventoy2026 menu alias --drive <E:|/dev/sdb> --image </archivo.iso> --alias "Ubuntu 24.04 LTS"
      Define un nombre amigable para una imagen en el menú de arranque de Ventoy.

  ventoy2026 unattended list --drive <E:|/dev/sdb> [--json]
      Lista las plantillas de instalación desatendida (auto_install) asignadas en el pendrive.

  ventoy2026 unattended create --drive <E:|/dev/sdb> --image </win11.iso> --os <win11|win10|ubuntu|debian|fedora> [opciones]
      Genera el script desatendido en /ventoy/scripts/ y lo vincula en /ventoy/ventoy.json (auto_install).
      Opciones: --hostname, --user, --password, --locale, --keyboard, --tz, --product-key, --no-bypass-win11, --no-ssh, --timeout
      Sin --password se genera una contraseña aleatoria y se muestra una sola vez.

  ventoy2026 unattended remove --drive <E:|/dev/sdb> --image </win11.iso> [--yes] [--dry-run]
      Elimina la asignación auto_install de la imagen y su plantilla asociada.

  ventoy2026 catalog list [--category <windows|linux|rescue|croket>] [--json]
      Lista las imágenes ISO oficiales disponibles para descarga directa.

  ventoy2026 catalog download --drive <E:|/dev/sdb> --ids <id1,id2> [--position top|bottom] [--folder ISO] [--dry-run] [--json-progress]
      Descarga las ISOs oficiales con verificación SHA-256 y las inserta en el orden deseado del menú Ventoy.

  ventoy2026 lang list [--json] | lang import --file <pack.json|.crkwtranslation> | lang export --code <es-ES> --out <ruta>
      Gestiona paquetes de idioma externos (.json y .crkwtranslation).

  ventoy2026 repair install --drive <E:|/dev/sdb> [--include-support] [--dry-run] [--json-progress]
      Instala la ISO de reparación y mantenimiento IT de serie y opcionalmente la ISO bootable de Soporte (F8).

OPCIONES GLOBALES:
  --lang <es-ES|en-GB|fr-FR|pt-BR|...>  Fuerza el idioma de la consola
  -h, --help                            Muestra esta guía de ayuda
  -v, --version                         Muestra la versión de Ventoy 2026

EJEMPLOS:
  ventoy2026 install --drive E: --partition gpt --fs exfat --cluster 64kb --reserve 1gb
  ventoy2026 images add --drive E: --file C:\ISOs\ubuntu-24.04.iso --alias "Ubuntu 24.04 LTS"
  ventoy2026 menu order --drive E: --images "/Windows11.iso,/ubuntu-24.04.iso" --default "/Windows11.iso" --timeout 10
  ventoy2026 unattended create --drive E: --image /Windows11.iso --os win11 --hostname CROKET-PC --user croket --locale es-ES
  ventoy2026 update --all --yes
""",
        ["cli.error.missing_drive"] = "Debes especificar un pendrive con --drive <E:|/dev/sdb>.",
        ["cli.error.drive_not_found"] = "No se encontró el pendrive '{0}'. Ejecuta 'ventoy2026 list' para ver los disponibles.",
        ["cli.error.invalid_option"] = "Valor no válido para {0}: '{1}'.",
        ["cli.error.unknown_command"] = "Comando desconocido: '{0}'. Usa --help para ver los comandos disponibles.",
        ["cli.error.missing_file"] = "Debes especificar el archivo de imagen con --file <ruta>.",
        ["cli.error.missing_image"] = "Debes especificar la ruta de la imagen en el pendrive con --image </archivo.iso>.",
        ["cli.error.missing_images_order"] = "Debes indicar el orden de imágenes con --images \"/a.iso,/b.iso\"."
    };

    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        ["app.title"] = "Ventoy 2026 by CroketWorld",
        ["app.url"] = "https://croket.tech",
        ["app.subtitle"] = "Cross-platform Windows & Linux Console (.NET 11)",

        ["menu.main.header"] = "MAIN MENU",
        ["menu.main.install"] = "Install",
        ["menu.main.update"] = "Update",
        ["menu.main.images"] = "ISO Images & Boot Menu Order",
        ["menu.main.unattended"] = "Unattended Installations (auto_install)",
        ["menu.main.catalog"] = "Download Official ISOs (repositories)",
        ["menu.main.repair"] = "IT Repair ISO & Boot Support (croket.tech)",
        ["menu.main.language"] = "Language (.json / .crkwtranslation)",
        ["menu.main.help"] = "Help",
        ["menu.main.exit"] = "Exit",
        ["menu.prompt"] = "Select an option",
        ["menu.back"] = "Go back",
        ["menu.refresh"] = "Refresh USB drive list",
        ["menu.invalid"] = "Invalid option. Please try again.",
        ["menu.press_key"] = "Press Enter to continue...",
        ["menu.bye"] = "Exiting Ventoy 2026. See you soon!",

        ["lang.header"] = "SELECT LANGUAGE",
        ["lang.es"] = "Español",
        ["lang.en"] = "English",
        ["lang.changed"] = "Language switched to English.",

        ["drive.installed_tag"] = "installed",
        ["drive.none_found"] = "No connected USB flash drives were detected.",
        ["drive.none_installed"] = "No USB drives with Ventoy installed were detected.",
        ["drive.detection_failed"] = "The USB drives could not be read: {0}",
        ["drive.changed"] = "{0} is no longer the drive you chose. Nothing was written. Choose it again.",
        ["drive.unidentified"] = "{0} gives no identifier of its own, so there is no way to check that it is the one you chose. Nothing was written.",
        ["drive.no_serial"] = "{0} gives no serial number. Give its model and its size too, with --hardware-model and --hardware-size. Nothing was written.",
        ["drive.no_unique_id"] = "{0} gives no unique identifier, only a serial number. Give its model and its size too, with --hardware-model and --hardware-size. Nothing was written.",
        ["drive.scanning"] = "Scanning connected USB drives...",

        ["update.header"] = "UPDATE VENTOY",
        ["update.select_hint"] = "Select the Ventoy USB drive you want to update:",
        ["update.all"] = "Update all",
        ["update.running"] = "Updating Ventoy on {0}...",
        ["update.running_all"] = "Updating {0} Ventoy drives ({1}/{2}): {3}",
        ["update.success"] = "Update completed successfully on {0}. Your ISO files remain untouched.",
        ["update.all_success"] = "All {0} Ventoy USB drives were updated successfully.",
        ["update.failed"] = "Failed to update {0}: {1}",

        ["install.step1.header"] = "INSTALL VENTOY — STEP 1/7: SELECT USB DRIVE",
        ["install.step2.header"] = "INSTALL VENTOY — STEP 2/7: PARTITION STYLE",
        ["install.step3.header"] = "INSTALL VENTOY — STEP 3/7: FILESYSTEM FORMAT",
        ["install.step4.header"] = "INSTALL VENTOY — STEP 4/7: CLUSTER SIZE",
        ["install.step5.header"] = "INSTALL VENTOY — STEP 5/7: PRESERVE SPACE AT END OF DISK",
        ["install.step6.header"] = "INSTALL VENTOY — STEP 6/7: PARTITION ALIGNMENT",
        ["install.step7.header"] = "INSTALL VENTOY — STEP 7/7: SUMMARY & CONFIRMATION",

        ["install.default_tag"] = "default",
        ["install.cluster.default"] = "Default",
        ["install.reserve.prompt"] = "Preserve some space at the end of the disk? (Y/N) [N]",
        ["install.reserve.size_prompt"] = "Enter reserved size (e.g. 1gb, 512mb) or type '0' to go back",
        ["install.reserve.invalid"] = "Invalid size format. Use values like '1gb' or '512mb'.",
        ["install.reserve.too_large"] = "Reserved space exceeds available capacity on drive ({0}).",
        ["install.reserve.none"] = "No (0 MB)",

        ["install.align4k.prompt"] = "Align partition with 4KB? (Y/N) [Y]",
        ["install.yes"] = "Yes",
        ["install.no"] = "No",

        ["install.summary.drive"] = "USB Drive",
        ["install.summary.partition"] = "Partition style",
        ["install.summary.fs"] = "Filesystem",
        ["install.summary.cluster"] = "Cluster size",
        ["install.summary.reserve"] = "Reserved space at end",
        ["install.summary.align4k"] = "Align partition with 4KB",
        ["install.summary.action_install"] = "Start installation",

        ["install.confirm1"] = "WARNING: ALL data on {0} will be erased. Continue? (Y/N) [N]",
        ["install.confirm2"] = "DOUBLE CHECK: This will destroy all partitions on {0}. Are you completely sure? (Y/N) [N]",
        ["install.confirm_no_serial"] = "This drive cannot be fully identified: {0} ({1}, {2}) gives no serial number. If another one like it is connected, unplug it before you go on. Are you sure this is the one?",
        ["install.cancelled"] = "Installation cancelled by user.",
        ["install.unsupported.fs"] = "Windows cannot prepare the drive with that filesystem. Use exFAT, NTFS, FAT32 or UDF.",
        ["install.unsupported.cluster"] = "That cluster size cannot be applied on this system with that format. Use the default size.",
        ["install.unsupported.align"] = "Ventoy always aligns the partitions to 4 KB: it cannot be turned off.",
        ["install.unsupported.label"] = "On Windows, the Ventoy installer always sets the label \"Ventoy\". You can change it later in File Explorer.",
        ["install.invalid.label"] = "The label can have up to 11 plain letters, digits, hyphens and underscores, without spaces.",
        ["install.missing_tool"] = "The program {0}, needed for that format, is missing. Install it and try again. Nothing was written.",
        ["install.package_incomplete"] = "The folder {0} does not have the complete official release of Ventoy ({1} is missing). Download it from https://www.ventoy.net, unpack it and set its folder in the variable VENTOY_HOME.",
        ["install.croket_menu_incomplete"] = "The folder {0} does not have the complete boot menu of CroketWorld ({1} is missing). Use --boot-menu official, or set the right folder in the variable VENTOY_HOME.",
        ["install.needs_admin"] = "Administrator permission is needed. Open the application as administrator and try again.",
        ["protection.blocks"] = "Controlled folder access of Windows is on and would stop Ventoy halfway: the drive would be left without partitions. Nothing was written.",
        ["protection.how_to_allow"] = "To allow only this program:\n1. Open Windows Security and go to \"Virus & threat protection\".\n2. Choose \"Manage ransomware protection\" and then \"Allow an app through Controlled folder access\".\n3. Choose \"Add an allowed app\", \"Browse all apps\", and pick:\n{0}\nThere is no need to turn the protection off. If the computer belongs to a company, ask whoever manages it.",
        ["protection.unknown"] = "It was not possible to check whether Windows will block Ventoy. If it does so halfway, the drive will be left without partitions. Nothing has been written yet.",
        ["protection.other_antivirus"] = "Another antivirus is on ({0}), and it is not possible to check whether it will block Ventoy. If it does so halfway, the drive will be left without partitions. See first whether it has a protection against ransomware or for disks. Nothing has been written yet.",
        ["protection.audit"] = "Controlled folder access is in audit mode: it takes note, but does not block.",
        ["protection.continue"] = "Go on anyway? (Y/N) [N]",
        ["protection.continue_window"] = "Go on anyway?",
        ["protection.flag_hint"] = "To go on anyway, add --accept-protection-risk.",
        ["failure.denied"] = "Windows did not allow writing to the drive (error {0}). It is almost always Controlled folder access of Windows, or another antivirus.",
        ["failure.write_protected"] = "The drive is write-protected (error {0}). If it has a lock switch, move it.",
        ["failure.in_use"] = "Another program is using the drive. Close the windows and programs that have it open and try again.",
        ["failure.unplugged"] = "The drive stopped answering (error {0}). Plug it straight into the computer, in another port, and try again.",
        ["failure.write_error"] = "Windows gave error {0} while writing to the drive.",
        ["failure.no_partitions"] = "WARNING: the drive may have been left without partitions and without the files that it had.\nTo recover it:\n1. Solve the cause of the failure.\n2. Unplug it and plug it in again.\n3. Install Ventoy on it again.\nTo use it as an ordinary drive, create a new volume in Disk Management (Windows + X) or in the disks program of Linux. Check first that it is the right disk.\nIf you need the files that it had, do not write anything else to it.",
        ["failure.update_unfinished"] = "WARNING: the update may be unfinished and the drive may not boot.\nDo not format it yet. If you can see your files, copy them somewhere else. Then solve the cause of the failure and update again.",
        ["install.exit_code"] = "the Ventoy installer ended with code {0}",
        ["install.format_failed"] = "Ventoy is installed, but {0} could not apply the chosen format: {1}",
        ["install.no_interrupt"] = "The drive is being written. It cannot be stopped without breaking it: wait until it ends.",
        ["install.wait"] = "An operation is running. Wait until it ends before closing.",
        ["install.press_enter"] = "Press Enter to continue, or 0 to go back",
        ["install.cluster.only_default"] = "With this format and on this system, Ventoy chooses the cluster size.",
        ["install.running"] = "Installing Ventoy on {0}...",
        ["install.success"] = "Ventoy was successfully installed on {0}!",
        ["install.failed"] = "Installation failed on {0}: {1}",

        ["progress.initializing"] = "Preparing Ventoy backend...",
        ["progress.unmounting"] = "Unmounting device volumes...",
        ["progress.partitioning"] = "Creating partition table ({0})...",
        ["progress.formatting"] = "Formatting main data partition ({0})...",
        ["progress.writing_boot"] = "Writing GRUB2 bootloader and VTOYEFI partition...",
        ["progress.aligning"] = "Verifying 4KB alignment and disk signature...",
        ["progress.syncing"] = "Syncing disk buffers...",
        ["progress.completed"] = "Operation completed.",
        ["progress.writing"] = "Writing to the drive...",
        ["progress.partitions"] = "Creating the partitions...",
        ["progress.data_partition"] = "Formatting the data partition...",

        ["images.select_drive.header"] = "IMAGES & BOOT MENU — SELECT USB DRIVE",
        ["images.select_drive.hint"] = "Select the Ventoy USB drive you want to manage:",
        ["images.hub.header"] = "IMAGE & BOOT MENU MANAGER — {0}",
        ["images.hub.list"] = "View installed images and current boot order",
        ["images.hub.add"] = "Add bootable image (.iso, .wim, .img, .vhd, .vhdx, .efi)",
        ["images.hub.order"] = "Configure Ventoy boot menu load order",
        ["images.hub.remove"] = "Remove an image file from USB drive",
        ["images.hub.json"] = "Preview generated /ventoy/ventoy.json",
        ["images.list.header"] = "IMAGES ON {0} (BOOT LOAD ORDER)",
        ["images.list.empty"] = "No bootable image files found on this USB drive yet.",
        ["images.list.default_tag"] = "DEFAULT",
        ["images.add.header"] = "ADD IMAGE TO {0}",
        ["images.add.path_prompt"] = "Local path to image file (.iso, .wim, .img, .vhd, .vhdx, .efi) or '0' to go back",
        ["images.add.folder_prompt"] = "Target subfolder on USB drive (Enter = root '/', e.g. ISO)",
        ["images.add.alias_prompt"] = "Custom Ventoy boot menu alias (optional, press Enter to skip)",
        ["images.add.running"] = "Copying image to {0}...",
        ["images.add.success"] = "Image {0} added to {1} and registered in /ventoy/ventoy.json.",
        ["images.progress.copying"] = "Copying {0} ({1})...",
        ["images.progress.updating_json"] = "Updating /ventoy/ventoy.json...",
        ["images.remove.header"] = "REMOVE IMAGE FROM {0}",
        ["images.remove.confirm"] = "Are you sure you want to delete '{0}' from the USB drive? (Y/N) [N]",
        ["images.remove.cancelled"] = "Deletion cancelled.",
        ["images.remove.success"] = "Image '{0}' removed from USB drive and boot order.",
        ["images.error.unsupported_ext"] = "Unsupported extension. Ventoy supports: {0}",
        ["images.error.file_not_found"] = "File '{0}' was not found.",
        ["images.error.not_mounted"] = "The data partition on {0} is not mounted. Mount it before managing images.",
        ["images.error.no_space"] = "Insufficient free space on USB drive (required: {0}, free: {1}).",
        ["images.error.invalid_path"] = "Invalid image path: '{0}'.",

        ["menu_order.header"] = "VENTOY BOOT MENU LOAD ORDER — {0}",
        ["menu_order.settings_line"] = "View: {0} | Timeout: {1} | Default: {2}",
        ["menu_order.mode_list"] = "ListView",
        ["menu_order.mode_tree"] = "TreeView",
        ["menu_order.timeout_disabled"] = "Disabled",
        ["menu_order.default_first"] = "First image",
        ["menu_order.action_up"] = "Move up (↑)",
        ["menu_order.action_down"] = "Move down (↓)",
        ["menu_order.action_top"] = "Move to top (#1)",
        ["menu_order.action_default"] = "Set as default boot image",
        ["menu_order.action_alias"] = "Edit custom menu alias",
        ["menu_order.action_timeout"] = "Set auto-boot timeout (seconds)",
        ["menu_order.action_mode"] = "Toggle menu view mode (List / Tree)",
        ["menu_order.action_save"] = "Save changes to /ventoy/ventoy.json",
        ["menu_order.pick_image"] = "Image number to move/edit",
        ["menu_order.timeout_prompt"] = "Auto-boot timeout in seconds (0 = disable)",
        ["menu_order.alias_prompt"] = "New alias for {0} (leave empty to clear)",
        ["menu_order.saved"] = "Boot order and menu settings saved to {0}/ventoy/ventoy.json.",
        ["menu_order.json_header"] = "PREVIEW OF /ventoy/ventoy.json — {0}",

        ["unattended.header"] = "UNATTENDED INSTALLATIONS (AUTO_INSTALL) — {0}",
        ["unattended.hub.list"] = "View assigned unattended profiles",
        ["unattended.hub.create"] = "Create & attach unattended profile to an ISO",
        ["unattended.hub.remove"] = "Remove unattended assignment",
        ["unattended.empty"] = "No unattended installation scripts are configured on this USB drive.",
        ["unattended.pick_iso"] = "Select the ISO image to bind the unattended script to:",
        ["unattended.pick_os"] = "Select the target OS template family:",
        ["unattended.prompt_host"] = "Computer hostname [CROKET-PC]",
        ["unattended.prompt_user"] = "Administrator username [croket]",
        ["unattended.prompt_pass"] = "Initial password [Enter: generate a random one]",
        ["unattended.generated_password"] = "Generated password: {0}\n  Write it down: it will not be shown again.",
        ["unattended.error.known_password"] = "That password is public. Choose another one or leave it empty to generate a random one.",
        ["unattended.prompt_locale"] = "Locale (e.g. es-ES, en-GB) [en-GB]",
        ["unattended.prompt_kb"] = "Keyboard layout (e.g. es, gb, us) [gb]",
        ["unattended.prompt_key"] = "Windows product key (optional, press Enter to skip)",
        ["unattended.prompt_bypass"] = "Bypass Windows 11 TPM/SecureBoot/RAM checks? (Y/N) [Y]",
        ["unattended.prompt_ssh"] = "Enable OpenSSH server automatically? (Y/N) [Y]",
        ["unattended.created"] = "Template '{0}' generated and linked to '{1}' in /ventoy/ventoy.json (auto_install).",
        ["unattended.removed"] = "Unattended installation removed for '{0}'.",
        ["unattended.not_found"] = "No auto_install binding found for '{0}'.",

        ["catalog.header"] = "DOWNLOAD OFFICIAL OS ISO IMAGES — {0}",
        ["catalog.downloading"] = "Downloading {0} ({1}/{2})...",
        ["unattended.invalid.host"] = "The computer name can only have plain letters, digits and hyphens; on Windows, up to 15.",
        ["unattended.invalid.user"] = "The user name is not valid. On Linux: plain lower-case letters, digits, hyphens and underscores.",
        ["unattended.invalid.password"] = "The password has characters that cannot be typed in the installer.",
        ["unattended.invalid.locale"] = "The language is written like es-ES or en-GB.",
        ["unattended.invalid.keyboard"] = "The keyboard is written like es, gb or us.",
        ["unattended.invalid.timezone"] = "That time zone is not known. Example: Europe/Madrid.",
        ["unattended.erases_disk"] = "When that image starts, the installation can erase the disk of the computer without asking.",
        ["config.unreadable"] = "{0} cannot be read. Nothing was changed. Fix or remove the file and try again. Detail: {1}",
        ["catalog.preview"] = "{0} would be downloaded and its SHA-256 checked.",
        ["catalog.no_space"] = "{0} does not fit: {1} MB are needed and {2} MB are free.",
        ["catalog.download_failed"] = "{0} could not be downloaded: {1}",
        ["catalog.completed"] = "{0} official ISO(s) downloaded and inserted into {1} boot menu order.",
        ["catalog.pick_ids"] = "Enter comma-separated numbers in desired boot order (e.g. 1,3,2) or 0 to go back",
        ["catalog.pick_pos"] = "Insertion position in Ventoy menu: 1=Top (#1), 2=Bottom [2]",
        ["repair.header"] = "DEFAULT IT REPAIR ISO (PHASE 8) & BOOT SUPPORT ISO (PHASE 7) — {0}",
        ["repair.install_it"] = "Install bundled IT Repair & Maintenance ISO (CroketWorld-IT-Repair-2026.iso)",
        ["repair.install_support"] = "Install bootable Support ISO (.NET 11 -> support.croket.tech, Ventoy F8 hotkey)",
        ["lang.import_prompt"] = "Path to .json or .crkwtranslation file to import (or 0 to go back)",
        ["lang.imported"] = "Language pack '{0}' ({1}) imported and activated.",

        ["help.header"] = "USAGE GUIDE & CLI COMMANDS",
        ["help.body"] = """
Ventoy 2026 by CroketWorld installs/updates Ventoy, copies bootable images, and configures the Ventoy boot menu load order across Windows and Linux.

INTERACTIVE MODE:
  Run 'ventoy2026' without arguments to open the step-by-step console wizard with drive list refresh, image manager, boot load ordering, and colored progress bar.

COMMAND-LINE ARGUMENTS:
  ventoy2026 list [--installed-only] [--json]
      Lists connected USB flash drives and shows whether Ventoy is installed.

  ventoy2026 install --drive <E:|/dev/sdb> [options]
      Installs Ventoy onto the selected USB drive.
      Options:
        --partition <mbr|gpt>           Partition style (default: mbr)
        --boot-menu <official|croketworld>  Boot menu, also in update (default: official)
        --fs <exfat|ntfs|fat32|udf|...> Filesystem format (default: exfat)
        --cluster <default|2kb..32mb>   Cluster size; only on Linux with exFAT, NTFS or FAT32
        --reserve <1gb|512mb>           Preserve space at the end of the disk
        --label <name>                  Volume label; only on Linux (default: Ventoy)
        --hardware-id <id>              Write only if the drive has this identifier (shown by list --json and, on Linux, by list)
        --hardware-model <model>        Model of the drive; needed if it gives no unique identifier or serial number
        --hardware-size <bytes>         Size of the drive in bytes; needed if it gives no unique identifier or serial number
        --accept-protection-risk        Go on without knowing if Windows or another antivirus will block it, also in update
        --yes                           Skip interactive confirmation prompts
        --dry-run                       Simulate operation without writing to disk
        --json-progress                 Emit JSON progress lines (for external UI / WinForms)

  ventoy2026 update --drive <E:|/dev/sdb> [--yes] [--dry-run] [--json-progress]
      Safely updates Ventoy while preserving your existing ISO files.

  ventoy2026 update --all [--yes] [--dry-run] [--json-progress]
      Updates all connected USB drives that already have Ventoy installed.

  ventoy2026 images list --drive <E:|/dev/sdb> [--json]
      Lists bootable images (.iso/.wim/.img/.vhd/.vhdx/.efi) in their current load order.

  ventoy2026 images add --drive <E:|/dev/sdb> --file <path.iso> [--folder ISO] [--alias "Name"] [--dry-run] [--json-progress]
      Copies a bootable image to the USB drive and registers it in /ventoy/ventoy.json.

  ventoy2026 images remove --drive <E:|/dev/sdb> --image </file.iso> [--yes] [--dry-run]
      Deletes a bootable image from the USB drive and removes it from the boot order.

  ventoy2026 menu show --drive <E:|/dev/sdb> [--json]
      Displays the current Ventoy boot menu configuration (/ventoy/ventoy.json).

  ventoy2026 menu order --drive <E:|/dev/sdb> --images "/win11.iso,/ubuntu.iso" [--default "/win11.iso"] [--timeout 10] [--mode list|tree]
      Sets the exact Ventoy boot menu load order, default image, and auto-boot timeout.

  ventoy2026 menu alias --drive <E:|/dev/sdb> --image </file.iso> --alias "Ubuntu 24.04 LTS"
      Assigns a friendly display alias to an image in the Ventoy boot menu.

  ventoy2026 unattended list --drive <E:|/dev/sdb> [--json]
      Lists configured unattended installation profiles (auto_install) on the USB drive.

  ventoy2026 unattended create --drive <E:|/dev/sdb> --image </win11.iso> --os <win11|win10|ubuntu|debian|fedora> [options]
      Generates the unattended script in /ventoy/scripts/ and binds it in /ventoy/ventoy.json (auto_install).
      Options: --hostname, --user, --password, --locale, --keyboard, --tz, --product-key, --no-bypass-win11, --no-ssh, --timeout
      Without --password, a random password is generated and shown only once.

  ventoy2026 unattended remove --drive <E:|/dev/sdb> --image </win11.iso> [--yes] [--dry-run]
      Removes the auto_install binding and associated script for the target image.

  ventoy2026 catalog list [--category <windows|linux|rescue|croket>] [--json]
      Lists curated official OS ISO images available for direct download.

  ventoy2026 catalog download --drive <E:|/dev/sdb> --ids <id1,id2> [--position top|bottom] [--folder ISO] [--dry-run] [--json-progress]
      Downloads official ISOs with SHA-256 verification and inserts them into the desired Ventoy menu order.

  ventoy2026 lang list [--json] | lang import --file <pack.json|.crkwtranslation> | lang export --code <en-GB> --out <path>
      Manages external language packs (.json and .crkwtranslation).

  ventoy2026 repair install --drive <E:|/dev/sdb> [--include-support] [--dry-run] [--json-progress]
      Installs the bundled default IT Repair & Maintenance ISO and optionally the bootable Support ISO (F8).

GLOBAL OPTIONS:
  --lang <es-ES|en-GB|fr-FR|pt-BR|...>  Override console language
  -h, --help                            Display this help guide
  -v, --version                         Show Ventoy 2026 version

EXAMPLES:
  ventoy2026 install --drive E: --partition gpt --fs exfat --cluster 64kb --reserve 1gb
  ventoy2026 images add --drive E: --file C:\ISOs\ubuntu-24.04.iso --alias "Ubuntu 24.04 LTS"
  ventoy2026 menu order --drive E: --images "/Windows11.iso,/ubuntu-24.04.iso" --default "/Windows11.iso" --timeout 10
  ventoy2026 unattended create --drive E: --image /Windows11.iso --os win11 --hostname CROKET-PC --user croket --locale en-GB
  ventoy2026 update --all --yes
""",
        ["cli.error.missing_drive"] = "You must specify a drive with --drive <E:|/dev/sdb>.",
        ["cli.error.drive_not_found"] = "USB drive '{0}' was not found. Run 'ventoy2026 list' to inspect connected drives.",
        ["cli.error.invalid_option"] = "Invalid value for {0}: '{1}'.",
        ["cli.error.unknown_command"] = "Unknown command: '{0}'. Use --help to view available commands.",
        ["cli.error.missing_file"] = "You must specify an image file with --file <path>.",
        ["cli.error.missing_image"] = "You must specify the image path on the USB drive with --image </file.iso>.",
        ["cli.error.missing_images_order"] = "You must specify the boot order with --images \"/a.iso,/b.iso\"."
    };
}
