import rootReadmeRaw from '../../README.md?raw';
import slnRaw from '../../Ventoy2026/Ventoy2026.sln?raw';
import directoryBuildPropsRaw from '../../Ventoy2026/Directory.Build.props?raw';
import editorConfigRaw from '../../Ventoy2026/.editorconfig?raw';
import readmeRaw from '../../Ventoy2026/README.md?raw';
import coreCsprojRaw from '../../Ventoy2026/src/Ventoy2026.Core/Ventoy2026.Core.csproj?raw';
import usbDriveModelRaw from '../../Ventoy2026/src/Ventoy2026.Core/Models/UsbDriveInfo.cs?raw';
import installOptionsRaw from '../../Ventoy2026/src/Ventoy2026.Core/Models/InstallOptions.cs?raw';
import progressModelRaw from '../../Ventoy2026/src/Ventoy2026.Core/Models/OperationProgress.cs?raw';
import imageModelsRaw from '../../Ventoy2026/src/Ventoy2026.Core/Models/VentoyImageModels.cs?raw';
import unattendedModelsRaw from '../../Ventoy2026/src/Ventoy2026.Core/Models/UnattendedModels.cs?raw';
import localizationRaw from '../../Ventoy2026/src/Ventoy2026.Core/Localization/LocalizationService.cs?raw';
import iDriveDetectorRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/IDriveDetector.cs?raw';
import winDetectorRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/WindowsDriveDetector.cs?raw';
import linDetectorRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/LinuxDriveDetector.cs?raw';
import iBackendRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/IVentoyBackend.cs?raw';
import existingBackendRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/ExistingVentoyBackend.cs?raw';
import iImageManagerRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/IVentoyImageManager.cs?raw';
import imageManagerRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/VentoyImageManager.cs?raw';
import iUnattendedRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/IUnattendedService.cs?raw';
import unattendedServiceRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/UnattendedService.cs?raw';
import orchestratorRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/VentoyOrchestrator.cs?raw';
import cliCsprojRaw from '../../Ventoy2026/src/Ventoy2026.Cli/Ventoy2026.Cli.csproj?raw';
import programRaw from '../../Ventoy2026/src/Ventoy2026.Cli/Program.cs?raw';
import parserRaw from '../../Ventoy2026/src/Ventoy2026.Cli/Cli/CommandLineParser.cs?raw';
import executorRaw from '../../Ventoy2026/src/Ventoy2026.Cli/Cli/CommandExecutor.cs?raw';
import rendererRaw from '../../Ventoy2026/src/Ventoy2026.Cli/Ui/ConsoleRenderer.cs?raw';
import menuRaw from '../../Ventoy2026/src/Ventoy2026.Cli/Ui/InteractiveMenu.cs?raw';
import winformsCsprojRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Ventoy2026.WinForms.csproj?raw';
import winformsProgramRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Program.cs?raw';
import winformsCliClientRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Services/VentoyCliClient.cs?raw';
import winformsThemeRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Theme/VentoyTheme.cs?raw';
import winformsMainFormRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.cs?raw';
import winformsMainFormDesignerRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Designer.cs?raw';
import winformsMainFormLocRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Localization.cs?raw';
import winformsMainFormInstallRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Install.cs?raw';
import winformsMainFormUpdateRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Update.cs?raw';
import winformsMainFormImagesRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Images.cs?raw';
import winformsMainFormUnattendedRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Unattended.cs?raw';
import winformsMainFormCatalogRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.CatalogAndLanguages.cs?raw';
import winformsMainFormHelpRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Help.cs?raw';
import winformsScriptPreviewRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/ScriptPreviewForm.cs?raw';
import winformsScriptPreviewDesignerRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/ScriptPreviewForm.Designer.cs?raw';
import winformsAliasPromptRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/AliasPromptForm.cs?raw';
import winformsAliasPromptDesignerRaw from '../../Ventoy2026/src/Ventoy2026.WinForms/Forms/AliasPromptForm.Designer.cs?raw';
import isoCatalogModelsRaw from '../../Ventoy2026/src/Ventoy2026.Core/Models/IsoCatalogModels.cs?raw';
import isoCatalogServiceRaw from '../../Ventoy2026/src/Ventoy2026.Core/Services/IsoCatalogService.cs?raw';
import translationPackRaw from '../../Ventoy2026/src/Ventoy2026.Core/Localization/TranslationPack.cs?raw';
import frJsonRaw from '../../Ventoy2026/translations/fr-FR.json?raw';
import ptCrkwRaw from '../../Ventoy2026/translations/pt-BR.crkwtranslation?raw';
import supportCsprojRaw from '../../Ventoy2026/src/Ventoy2026.SupportIso/Ventoy2026.SupportIso.csproj?raw';
import supportProgramRaw from '../../Ventoy2026/src/Ventoy2026.SupportIso/Program.cs?raw';
import buildSupportIsoRaw from '../../Ventoy2026/iso-builders/build-support-iso.sh?raw';
import buildItRepairIsoRaw from '../../Ventoy2026/iso-builders/build-it-repair-iso.sh?raw';
import archDocRaw from '../../Ventoy2026/docs/PHASE7_AND_8_ISO_ARCHITECTURE.md?raw';
import testsCsprojRaw from '../../Ventoy2026/tests/Ventoy2026.Tests/Ventoy2026.Tests.csproj?raw';
import installBackendTestsRaw from '../../Ventoy2026/tests/Ventoy2026.Tests/InstallOptionsAndBackendTests.cs?raw';
import imageManagerTestsRaw from '../../Ventoy2026/tests/Ventoy2026.Tests/VentoyImageManagerTests.cs?raw';
import unattendedTestsRaw from '../../Ventoy2026/tests/Ventoy2026.Tests/UnattendedServiceTests.cs?raw';
import catalogLocTestsRaw from '../../Ventoy2026/tests/Ventoy2026.Tests/IsoCatalogAndLocalizationTests.cs?raw';
import cliTestsRaw from '../../Ventoy2026/tests/Ventoy2026.Tests/CommandLineParserAndExecutorTests.cs?raw';

export interface SourceFileEntry {
  path: string;
  group: 'Solution' | 'Ventoy2026.Tests' | 'Ventoy2026.WinForms' | 'Ventoy2026.Cli' | 'Ventoy2026.Core' | 'Support & ISOs';
  content: string;
}

export const DOTNET_SOURCE_FILES: SourceFileEntry[] = [
  { path: 'README.md', group: 'Solution', content: rootReadmeRaw },
  { path: 'Ventoy2026/Ventoy2026.sln', group: 'Solution', content: slnRaw },
  { path: 'Ventoy2026/Directory.Build.props', group: 'Solution', content: directoryBuildPropsRaw },
  { path: 'Ventoy2026/.editorconfig', group: 'Solution', content: editorConfigRaw },
  { path: 'Ventoy2026/README.md', group: 'Solution', content: readmeRaw },
  { path: 'Ventoy2026/tests/Ventoy2026.Tests/Ventoy2026.Tests.csproj', group: 'Ventoy2026.Tests', content: testsCsprojRaw },
  { path: 'Ventoy2026/tests/Ventoy2026.Tests/InstallOptionsAndBackendTests.cs', group: 'Ventoy2026.Tests', content: installBackendTestsRaw },
  { path: 'Ventoy2026/tests/Ventoy2026.Tests/VentoyImageManagerTests.cs', group: 'Ventoy2026.Tests', content: imageManagerTestsRaw },
  { path: 'Ventoy2026/tests/Ventoy2026.Tests/UnattendedServiceTests.cs', group: 'Ventoy2026.Tests', content: unattendedTestsRaw },
  { path: 'Ventoy2026/tests/Ventoy2026.Tests/IsoCatalogAndLocalizationTests.cs', group: 'Ventoy2026.Tests', content: catalogLocTestsRaw },
  { path: 'Ventoy2026/tests/Ventoy2026.Tests/CommandLineParserAndExecutorTests.cs', group: 'Ventoy2026.Tests', content: cliTestsRaw },
  { path: 'Ventoy2026/docs/PHASE7_AND_8_ISO_ARCHITECTURE.md', group: 'Support & ISOs', content: archDocRaw },
  { path: 'Ventoy2026/src/Ventoy2026.SupportIso/Program.cs', group: 'Support & ISOs', content: supportProgramRaw },
  { path: 'Ventoy2026/src/Ventoy2026.SupportIso/Ventoy2026.SupportIso.csproj', group: 'Support & ISOs', content: supportCsprojRaw },
  { path: 'Ventoy2026/iso-builders/build-support-iso.sh', group: 'Support & ISOs', content: buildSupportIsoRaw },
  { path: 'Ventoy2026/iso-builders/build-it-repair-iso.sh', group: 'Support & ISOs', content: buildItRepairIsoRaw },
  { path: 'Ventoy2026/translations/pt-BR.crkwtranslation', group: 'Support & ISOs', content: ptCrkwRaw },
  { path: 'Ventoy2026/translations/fr-FR.json', group: 'Support & ISOs', content: frJsonRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Ventoy2026.WinForms.csproj', group: 'Ventoy2026.WinForms', content: winformsCsprojRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Program.cs', group: 'Ventoy2026.WinForms', content: winformsProgramRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Services/VentoyCliClient.cs', group: 'Ventoy2026.WinForms', content: winformsCliClientRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Designer.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormDesignerRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Localization.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormLocRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Install.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormInstallRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Update.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormUpdateRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Images.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormImagesRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Unattended.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormUnattendedRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.CatalogAndLanguages.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormCatalogRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/MainForm.Help.cs', group: 'Ventoy2026.WinForms', content: winformsMainFormHelpRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/ScriptPreviewForm.cs', group: 'Ventoy2026.WinForms', content: winformsScriptPreviewRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/ScriptPreviewForm.Designer.cs', group: 'Ventoy2026.WinForms', content: winformsScriptPreviewDesignerRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/AliasPromptForm.cs', group: 'Ventoy2026.WinForms', content: winformsAliasPromptRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Forms/AliasPromptForm.Designer.cs', group: 'Ventoy2026.WinForms', content: winformsAliasPromptDesignerRaw },
  { path: 'Ventoy2026/src/Ventoy2026.WinForms/Theme/VentoyTheme.cs', group: 'Ventoy2026.WinForms', content: winformsThemeRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Cli/Ventoy2026.Cli.csproj', group: 'Ventoy2026.Cli', content: cliCsprojRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Cli/Program.cs', group: 'Ventoy2026.Cli', content: programRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Cli/Ui/InteractiveMenu.cs', group: 'Ventoy2026.Cli', content: menuRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Cli/Ui/ConsoleRenderer.cs', group: 'Ventoy2026.Cli', content: rendererRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Cli/Cli/CommandLineParser.cs', group: 'Ventoy2026.Cli', content: parserRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Cli/Cli/CommandExecutor.cs', group: 'Ventoy2026.Cli', content: executorRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Ventoy2026.Core.csproj', group: 'Ventoy2026.Core', content: coreCsprojRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/IsoCatalogService.cs', group: 'Ventoy2026.Core', content: isoCatalogServiceRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Localization/TranslationPack.cs', group: 'Ventoy2026.Core', content: translationPackRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/UnattendedService.cs', group: 'Ventoy2026.Core', content: unattendedServiceRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/IUnattendedService.cs', group: 'Ventoy2026.Core', content: iUnattendedRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/VentoyImageManager.cs', group: 'Ventoy2026.Core', content: imageManagerRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/IVentoyImageManager.cs', group: 'Ventoy2026.Core', content: iImageManagerRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/ExistingVentoyBackend.cs', group: 'Ventoy2026.Core', content: existingBackendRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/VentoyOrchestrator.cs', group: 'Ventoy2026.Core', content: orchestratorRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/WindowsDriveDetector.cs', group: 'Ventoy2026.Core', content: winDetectorRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/LinuxDriveDetector.cs', group: 'Ventoy2026.Core', content: linDetectorRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/IDriveDetector.cs', group: 'Ventoy2026.Core', content: iDriveDetectorRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Services/IVentoyBackend.cs', group: 'Ventoy2026.Core', content: iBackendRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Localization/LocalizationService.cs', group: 'Ventoy2026.Core', content: localizationRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Models/IsoCatalogModels.cs', group: 'Ventoy2026.Core', content: isoCatalogModelsRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Models/UnattendedModels.cs', group: 'Ventoy2026.Core', content: unattendedModelsRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Models/VentoyImageModels.cs', group: 'Ventoy2026.Core', content: imageModelsRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Models/UsbDriveInfo.cs', group: 'Ventoy2026.Core', content: usbDriveModelRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Models/InstallOptions.cs', group: 'Ventoy2026.Core', content: installOptionsRaw },
  { path: 'Ventoy2026/src/Ventoy2026.Core/Models/OperationProgress.cs', group: 'Ventoy2026.Core', content: progressModelRaw }
];
