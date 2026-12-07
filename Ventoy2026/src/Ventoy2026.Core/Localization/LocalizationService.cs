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

    public LocalizationService(AppLanguage? initialLanguage = null)
    {
        CurrentLanguage = initialLanguage ?? DetectSystemLanguage();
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
    }

    public bool TrySetLanguage(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        var norm = code.Trim().ToLowerInvariant();
        if (norm is "es" or "es-es" or "spanish" or "español")
        {
            CurrentLanguage = AppLanguage.Spanish;
            return true;
        }
        if (norm is "en" or "en-us" or "en-gb" or "english" or "inglés")
        {
            CurrentLanguage = AppLanguage.English;
            return true;
        }
        return false;
    }

    public string T(string key, params object[] args)
    {
        var table = CurrentLanguage == AppLanguage.Spanish ? Spanish : English;
        var template = table.TryGetValue(key, out var val)
            ? val
            : English.TryGetValue(key, out var fallback) ? fallback : key;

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
        ["menu.main.language"] = "Idioma",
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
        ["install.cancelled"] = "Instalación cancelada por el usuario.",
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
        --fs <exfat|ntfs|fat32|udf|...> Sistema de archivos (por defecto: exfat)
        --cluster <default|2kb..32mb>   Tamaño de cluster (por defecto: default)
        --reserve <1gb|512mb>           Espacio reservado al final del disco
        --align4k <true|false>          Alinear partición con 4KB (por defecto: true)
        --label <nombre>                Etiqueta del volumen (por defecto: Ventoy)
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

OPCIONES GLOBALES:
  --lang <es|en>    Fuerza el idioma de la consola
  -h, --help        Muestra esta guía de ayuda
  -v, --version     Muestra la versión de Ventoy 2026

EJEMPLOS:
  ventoy2026 install --drive E: --partition gpt --fs exfat --cluster 64kb --reserve 1gb
  ventoy2026 images add --drive E: --file C:\ISOs\ubuntu-24.04.iso --alias "Ubuntu 24.04 LTS"
  ventoy2026 menu order --drive E: --images "/Windows11.iso,/ubuntu-24.04.iso" --default "/Windows11.iso" --timeout 10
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
        ["menu.main.language"] = "Language",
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
        ["install.cancelled"] = "Installation cancelled by user.",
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
        --fs <exfat|ntfs|fat32|udf|...> Filesystem format (default: exfat)
        --cluster <default|2kb..32mb>   Cluster size (default: default)
        --reserve <1gb|512mb>           Preserve space at the end of the disk
        --align4k <true|false>          Align partition with 4KB (default: true)
        --label <name>                  Volume label (default: Ventoy)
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

GLOBAL OPTIONS:
  --lang <es|en>    Override console language
  -h, --help        Display this help guide
  -v, --version     Show Ventoy 2026 version

EXAMPLES:
  ventoy2026 install --drive E: --partition gpt --fs exfat --cluster 64kb --reserve 1gb
  ventoy2026 images add --drive E: --file C:\ISOs\ubuntu-24.04.iso --alias "Ubuntu 24.04 LTS"
  ventoy2026 menu order --drive E: --images "/Windows11.iso,/ubuntu-24.04.iso" --default "/Windows11.iso" --timeout 10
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
