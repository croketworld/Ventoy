import React, { useState } from 'react';
import { ArrowDown, ArrowUp, Check, Download, Globe, Plus, ShieldCheck, Wrench } from 'lucide-react';
import {
  BUILTIN_AND_SAMPLE_TRANSLATION_PACKS,
  OFFICIAL_ISO_CATALOG,
  type CatalogCategory,
  type ExternalTranslationPackInfo
} from '../data/officialCatalog';
import {
  type AppLang,
  type BootImageItem,
  type HostOs,
  type SimulatedUsbDrive,
  type VentoyMenuConfig,
  formatImageSizeMb,
  getDriveLetter,
  normalizeVentoyPath
} from '../types/ventoy';

interface CatalogAndTranslationsPanelProps {
  os: HostOs;
  lang: AppLang;
  exeName: string;
  installedDrives: SimulatedUsbDrive[];
  busy: boolean;
  dryRun: boolean;
  onRunCatalogDownload: (
    drive: SimulatedUsbDrive,
    orderedIsoIds: string[],
    position: 'top' | 'bottom',
    cliPreview: string,
    nextImages: BootImageItem[],
    nextMenuConfig: VentoyMenuConfig
  ) => void;
}

export const CatalogAndTranslationsPanel: React.FC<CatalogAndTranslationsPanelProps> = ({
  os,
  lang,
  exeName,
  installedDrives,
  busy,
  dryRun,
  onRunCatalogDownload
}) => {
  const isEs = lang === 'es';
  const [driveId, setDriveId] = useState(installedDrives[0]?.id ?? '');
  const [categoryFilter, setCategoryFilter] = useState<'ALL' | CatalogCategory>('ALL');
  const [dropdownPickId, setDropdownPickId] = useState(OFFICIAL_ISO_CATALOG[2]?.id ?? '');
  const [selectedIds, setSelectedIds] = useState<string[]>([
    'croket-it-repair-2026',
    'ubuntu-24.04-desktop'
  ]);
  const [insertPosition, setInsertPosition] = useState<'top' | 'bottom'>('bottom');
  const [targetFolder, setTargetFolder] = useState('ISO');

  // Phase 5B Translations Engine State
  const [packs, setPacks] = useState<ExternalTranslationPackInfo[]>(BUILTIN_AND_SAMPLE_TRANSLATION_PACKS);
  const [activeLocale, setActiveLocale] = useState<string>(isEs ? 'es-ES' : 'en-GB');
  const [importDraft, setImportDraft] = useState(
    `# CRKWTRANSLATION v1\n@locale: it-IT\n@name: Italiano (Italia)\n@author: CroketWorld User\n@version: 1.0.0\n@fallback: es-ES\n---\nmenu.main.header = MENU PRINCIPALE\nmenu.main.install = Installa\nmenu.main.update = Aggiorna\nmenu.main.catalog = Scarica ISO ufficiali`
  );
  const [importStatus, setImportStatus] = useState<string | null>(null);

  const targetDrive = installedDrives.find(d => d.id === driveId) ?? installedDrives[0] ?? null;

  const filteredCatalog =
    categoryFilter === 'ALL'
      ? OFFICIAL_ISO_CATALOG
      : OFFICIAL_ISO_CATALOG.filter(c => c.category === categoryFilter);

  const toggleSelect = (id: string) => {
    setSelectedIds(prev => (prev.includes(id) ? prev.filter(x => x !== id) : [...prev, id]));
  };

  const addFromDropdown = () => {
    if (!dropdownPickId) return;
    setSelectedIds(prev => (prev.includes(dropdownPickId) ? prev : [...prev, dropdownPickId]));
  };

  const moveSelected = (index: number, delta: -1 | 1) => {
    const target = index + delta;
    if (target < 0 || target >= selectedIds.length) return;
    setSelectedIds(prev => {
      const next = [...prev];
      const [item] = next.splice(index, 1);
      next.splice(target, 0, item);
      return next;
    });
  };

  const handleDownloadSelected = () => {
    if (!targetDrive || selectedIds.length === 0) return;
    const chosen = selectedIds
      .map(id => OFFICIAL_ISO_CATALOG.find(c => c.id === id))
      .filter((x): x is NonNullable<typeof x> => Boolean(x));

    const newItems: BootImageItem[] = chosen.map(entry => {
      const folder = entry.defaultFolder === 'ventoy' ? 'ventoy' : targetFolder.trim().replace(/^\/+|\/+$/g, '');
      const relPath = folder
        ? normalizeVentoyPath(`${folder}/${entry.fileName}`)
        : normalizeVentoyPath(entry.fileName);
      return {
        relativePath: relPath,
        fileName: entry.fileName,
        sizeMb: entry.sizeMb,
        alias: entry.suggestedAlias
      };
    });

    const newPathSet = new Set(newItems.map(i => i.relativePath.toLowerCase()));
    const keptExisting = targetDrive.images.filter(i => !newPathSet.has(i.relativePath.toLowerCase()));
    const merged = insertPosition === 'top' ? [...newItems, ...keptExisting] : [...keptExisting, ...newItems];

    const driveLetter = getDriveLetter(targetDrive, os);
    const cli = `${exeName} catalog download --drive ${driveLetter} --ids ${selectedIds.join(',')} --position ${insertPosition} --folder ${targetFolder || 'ISO'}${dryRun ? ' --dry-run' : ''} --json-progress`;

    onRunCatalogDownload(targetDrive, selectedIds, insertPosition, cli, merged, targetDrive.menuConfig);
  };

  const handleQuickRepairAndSupport = () => {
    if (!targetDrive) return;
    const repairEntry = OFFICIAL_ISO_CATALOG.find(c => c.id === 'croket-it-repair-2026')!;
    const relPath = `/ISO/${repairEntry.fileName}`;
    const newItem: BootImageItem = {
      relativePath: relPath,
      fileName: repairEntry.fileName,
      sizeMb: repairEntry.sizeMb,
      alias: repairEntry.suggestedAlias
    };
    const merged = [
      ...targetDrive.images.filter(i => i.relativePath.toLowerCase() !== relPath.toLowerCase()),
      newItem
    ];
    const driveLetter = getDriveLetter(targetDrive, os);
    const cli = `${exeName} repair install --drive ${driveLetter} --include-support${dryRun ? ' --dry-run' : ''} --json-progress`;
    onRunCatalogDownload(targetDrive, ['croket-it-repair-2026', 'croket-support-2026'], 'bottom', cli, merged, targetDrive.menuConfig);
  };

  const handleImportPack = () => {
    const trimmed = importDraft.trim();
    if (!trimmed) return;
    try {
      if (trimmed.startsWith('{')) {
        const parsed = JSON.parse(trimmed) as {
          locale?: string;
          name?: string;
          author?: string;
          fallback?: string;
          strings?: Record<string, string>;
        };
        const code = parsed.locale || 'custom-JSON';
        const strings = parsed.strings ?? {};
        const newPack: ExternalTranslationPackInfo = {
          localeCode: code,
          displayName: parsed.name || code,
          format: 'json',
          author: parsed.author || 'Custom JSON',
          fallbackLang: parsed.fallback?.startsWith('es') ? 'es' : 'en',
          keyCount: Object.keys(strings).length || 4,
          previewOverrides: {
            mainHeader: strings['menu.main.header'] || 'MAIN MENU',
            install: strings['menu.main.install'] || 'Install',
            update: strings['menu.main.update'] || 'Update',
            catalog: strings['menu.main.catalog'] || 'Official ISOs'
          }
        };
        setPacks(prev => [...prev.filter(p => p.localeCode !== code), newPack]);
        setActiveLocale(code);
        setImportStatus(isEs ? `Pack .json '${code}' importado y activado.` : `.json pack '${code}' imported and active.`);
        return;
      }

      // Parse .crkwtranslation format
      let locale = 'custom-CRKW';
      let name = 'Custom Pack';
      let author = 'CroketWorld Community';
      let fallback: 'es' | 'en' = 'en';
      const dict: Record<string, string> = {};
      for (const raw of trimmed.split('\n')) {
        const line = raw.trim();
        if (!line || line.startsWith('#') || line === '---') continue;
        if (line.startsWith('@locale:')) locale = line.slice(8).trim();
        else if (line.startsWith('@name:')) name = line.slice(6).trim();
        else if (line.startsWith('@author:')) author = line.slice(8).trim();
        else if (line.startsWith('@fallback:')) fallback = line.slice(10).trim().startsWith('es') ? 'es' : 'en';
        else if (line.includes('=')) {
          const [k, ...rest] = line.split('=');
          dict[k.trim()] = rest.join('=').trim();
        }
      }
      const newPack: ExternalTranslationPackInfo = {
        localeCode: locale,
        displayName: name,
        format: 'crkwtranslation',
        author,
        fallbackLang: fallback,
        keyCount: Object.keys(dict).length || 4,
        previewOverrides: {
          mainHeader: dict['menu.main.header'] || 'MAIN MENU',
          install: dict['menu.main.install'] || 'Install',
          update: dict['menu.main.update'] || 'Update',
          catalog: dict['menu.main.catalog'] || 'Official ISOs'
        }
      };
      setPacks(prev => [...prev.filter(p => p.localeCode !== locale), newPack]);
      setActiveLocale(locale);
      setImportStatus(
        isEs
          ? `Pack .crkwtranslation '${locale}' importado y activado.`
          : `.crkwtranslation pack '${locale}' imported and active.`
      );
    } catch {
      setImportStatus(isEs ? 'Formato inválido. Revisa la sintaxis .json o .crkwtranslation.' : 'Invalid syntax in .json / .crkwtranslation pack.');
    }
  };

  const activePack = packs.find(p => p.localeCode === activeLocale) ?? packs[0];

  return (
    <div className="space-y-6">
      {/* PHASE 5A + 8: Official OS ISO Repository Downloader */}
      <div className="grid grid-cols-1 gap-6 xl:grid-cols-12">
        <div className="space-y-3 xl:col-span-7">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h3 className="text-sm font-semibold text-white">
                {isEs
                  ? 'Fase 5A — Descarga desde Repositorios Oficiales + Orden de Menú'
                  : 'Phase 5A — Official Repository ISO Downloader & Boot Order'}
              </h3>
              <p className="text-[11px] text-slate-400">
                {isEs
                  ? 'Selecciona con el desplegable o marca de la lista los sistemas que quieras descargar (SHA-256) e insertar en el orden exacto de Ventoy.'
                  : 'Use the dropdown or multi-select checklist to download official OS ISOs (SHA-256 verified) in your exact Ventoy boot order.'}
              </p>
            </div>
            <button
              type="button"
              disabled={busy || !targetDrive}
              onClick={handleQuickRepairAndSupport}
              className="flex items-center gap-1.5 rounded border border-emerald-500/40 bg-emerald-500/10 px-3 py-1.5 text-xs font-semibold text-emerald-300 transition-colors hover:bg-emerald-500/20 disabled:opacity-40"
            >
              <Wrench className="h-3.5 w-3.5" />
              <span>{isEs ? 'Instalar ISO IT Repair + Soporte F8' : 'Install IT Repair + F8 Support ISO'}</span>
            </button>
          </div>

          <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-3">
            <div>
              <label className="mb-1 block text-[11px] text-slate-400">{isEs ? 'Pendrive destino' : 'Target USB'}</label>
              <select
                value={targetDrive?.id ?? ''}
                onChange={e => setDriveId(e.target.value)}
                disabled={busy || installedDrives.length === 0}
                className="w-full rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 text-xs text-white focus:border-cyan-400 focus:outline-none"
              >
                {installedDrives.map(d => (
                  <option key={d.id} value={d.id}>
                    {getDriveLetter(d, os)} — {d.name}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-[11px] text-slate-400">{isEs ? 'Categoría' : 'Category'}</label>
              <select
                value={categoryFilter}
                onChange={e => setCategoryFilter(e.target.value as 'ALL' | CatalogCategory)}
                className="w-full rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 text-xs text-white focus:border-cyan-400 focus:outline-none"
              >
                <option value="ALL">{isEs ? 'Todas las categorías' : 'All categories'}</option>
                <option value="Windows">Windows</option>
                <option value="LinuxDesktop">Linux Desktop</option>
                <option value="LinuxServer">Linux Server</option>
                <option value="RescueIT">Rescue / IT</option>
                <option value="CroketWorld">CroketWorld (Fases 7 & 8)</option>
              </select>
            </div>
            <div>
              <label className="mb-1 block text-[11px] text-slate-400">{isEs ? 'Añadir rápido (desplegable)' : 'Quick-add dropdown'}</label>
              <div className="flex gap-1">
                <select
                  value={dropdownPickId}
                  onChange={e => setDropdownPickId(e.target.value)}
                  className="min-w-0 flex-1 rounded border border-[#243040] bg-[#131C27] px-2 py-1.5 text-xs text-white focus:border-cyan-400 focus:outline-none"
                >
                  {OFFICIAL_ISO_CATALOG.map(c => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                    </option>
                  ))}
                </select>
                <button
                  type="button"
                  onClick={addFromDropdown}
                  className="rounded border border-cyan-500/50 bg-cyan-500/15 px-2 text-cyan-300 hover:bg-cyan-500/25"
                >
                  <Plus className="h-3.5 w-3.5" />
                </button>
              </div>
            </div>
          </div>

          {/* Multi-select official ISO list */}
          <div className="max-h-60 overflow-y-auto rounded border border-[#1E2937] bg-[#070B10] divide-y divide-[#15202C]">
            {filteredCatalog.map(item => {
              const checked = selectedIds.includes(item.id);
              return (
                <label
                  key={item.id}
                  className={`flex cursor-pointer items-start gap-3 px-3 py-2.5 text-xs transition-colors ${
                    checked ? 'bg-cyan-500/10' : 'hover:bg-white/[0.02]'
                  }`}
                >
                  <input
                    type="checkbox"
                    checked={checked}
                    onChange={() => toggleSelect(item.id)}
                    className="mt-0.5 accent-cyan-400"
                  />
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <span className="font-semibold text-white">{item.name}</span>
                      <span className="font-mono text-[11px] text-cyan-300">
                        {formatImageSizeMb(item.sizeMb)} · {item.arch}
                      </span>
                    </div>
                    <div className="mt-0.5 text-[11px] text-slate-400">
                      {isEs ? item.descriptionEs : item.descriptionEn}
                    </div>
                  </div>
                </label>
              );
            })}
          </div>
        </div>

        {/* Right: Exact Ventoy Menu Order Queue */}
        <div className="flex flex-col justify-between space-y-3 rounded border border-[#1E2937] bg-[#0B1117] p-4 xl:col-span-5">
          <div className="space-y-3">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-white">
                {isEs ? `Cola de descarga y orden Ventoy (${selectedIds.length})` : `Download Queue & Boot Order (${selectedIds.length})`}
              </span>
              <span className="flex items-center gap-1 font-mono text-[10px] text-emerald-400">
                <ShieldCheck className="h-3 w-3" /> SHA-256
              </span>
            </div>

            {selectedIds.length === 0 ? (
              <div className="py-6 text-center text-xs text-slate-500">
                {isEs ? 'Marca uno o varios OS de la izquierda.' : 'Check one or more OS images on the left.'}
              </div>
            ) : (
              <div className="space-y-1.5">
                {selectedIds.map((id, idx) => {
                  const item = OFFICIAL_ISO_CATALOG.find(c => c.id === id);
                  if (!item) return null;
                  return (
                    <div
                      key={id}
                      className="flex items-center justify-between gap-2 rounded border border-[#1E2937] bg-[#070B10] px-2.5 py-2 text-xs"
                    >
                      <div className="min-w-0">
                        <span className="mr-2 font-mono font-bold text-cyan-400">#{idx + 1}</span>
                        <span className="text-slate-100">{item.name}</span>
                      </div>
                      <div className="flex shrink-0 items-center gap-1">
                        <button
                          type="button"
                          disabled={idx === 0}
                          onClick={() => moveSelected(idx, -1)}
                          className="rounded border border-[#243040] p-1 text-slate-300 hover:border-cyan-400 disabled:opacity-30"
                        >
                          <ArrowUp className="h-3 w-3" />
                        </button>
                        <button
                          type="button"
                          disabled={idx === selectedIds.length - 1}
                          onClick={() => moveSelected(idx, 1)}
                          className="rounded border border-[#243040] p-1 text-slate-300 hover:border-cyan-400 disabled:opacity-30"
                        >
                          <ArrowDown className="h-3 w-3" />
                        </button>
                      </div>
                    </div>
                  );
                })}
              </div>
            )}

            <div className="grid grid-cols-2 gap-2 pt-1 text-xs">
              <div>
                <label className="mb-1 block text-[11px] text-slate-400">
                  {isEs ? 'Insertar en el menú' : 'Insert position'}
                </label>
                <select
                  value={insertPosition}
                  onChange={e => setInsertPosition(e.target.value as 'top' | 'bottom')}
                  className="w-full rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 text-xs text-white"
                >
                  <option value="top">{isEs ? 'Al inicio (#1)' : 'At top (#1)'}</option>
                  <option value="bottom">{isEs ? 'Al final' : 'At bottom'}</option>
                </select>
              </div>
              <div>
                <label className="mb-1 block text-[11px] text-slate-400">
                  {isEs ? 'Carpeta en USB' : 'USB folder'}
                </label>
                <input
                  type="text"
                  value={targetFolder}
                  onChange={e => setTargetFolder(e.target.value)}
                  className="w-full rounded border border-[#243040] bg-[#131C27] px-2.5 py-1.5 font-mono text-xs text-white"
                />
              </div>
            </div>
          </div>

          <button
            type="button"
            disabled={busy || !targetDrive || selectedIds.length === 0}
            onClick={handleDownloadSelected}
            className="flex w-full items-center justify-center gap-2 rounded bg-cyan-500 px-4 py-2 text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400 disabled:opacity-40"
          >
            <Download className="h-3.5 w-3.5" />
            <span>
              {isEs
                ? `Descargar ${selectedIds.length} ISO(s) y aplicar orden Ventoy`
                : `Download ${selectedIds.length} ISO(s) & Apply Boot Order`}
            </span>
          </button>
        </div>
      </div>

      {/* PHASE 5B: Extensible Translations Engine (.json & .crkwtranslation) */}
      <div className="border-t border-[#1E2937] pt-5">
        <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            <Globe className="h-4 w-4 text-cyan-400" />
            <h3 className="text-sm font-semibold text-white">
              {isEs
                ? 'Fase 5B — Motor de Traducciones Extensibles (.json y .crkwtranslation)'
                : 'Phase 5B — Extensible Translations Engine (.json & .crkwtranslation)'}
            </h3>
          </div>
          <span className="font-mono text-[11px] text-slate-400">
            ./translations/*.json · *.crkwtranslation
          </span>
        </div>

        <div className="grid grid-cols-1 gap-4 xl:grid-cols-12">
          <div className="space-y-2 xl:col-span-6">
            <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
              {packs.map(p => {
                const isActive = p.localeCode === activePack.localeCode;
                return (
                  <button
                    key={p.localeCode}
                    type="button"
                    onClick={() => setActiveLocale(p.localeCode)}
                    className={`flex flex-col items-start rounded border p-2.5 text-left text-xs transition-colors ${
                      isActive
                        ? 'border-cyan-400 bg-cyan-500/10 text-white'
                        : 'border-[#1E2937] bg-[#0B1117] text-slate-300 hover:border-[#2E3F54]'
                    }`}
                  >
                    <div className="flex w-full items-center justify-between">
                      <span className="font-semibold">{p.displayName}</span>
                      {isActive && <Check className="h-3.5 w-3.5 text-cyan-400" />}
                    </div>
                    <div className="mt-0.5 font-mono text-[10px] text-slate-400">
                      {p.localeCode} · .{p.format} · {p.keyCount} keys
                    </div>
                  </button>
                );
              })}
            </div>

            {/* Live menu preview using active external pack */}
            <div className="rounded border border-[#1E2937] bg-[#070B10] p-3 font-mono text-[11px]">
              <div className="text-cyan-400">
                [{activePack.localeCode}] {activePack.previewOverrides.mainHeader}
              </div>
              <div className="mt-1 text-slate-300">
                1. {activePack.previewOverrides.install} · 2. {activePack.previewOverrides.update} · 5.{' '}
                {activePack.previewOverrides.catalog}
              </div>
            </div>
          </div>

          <div className="space-y-2 xl:col-span-6">
            <label className="block text-[11px] text-slate-400">
              {isEs
                ? 'Importar / probar un archivo .crkwtranslation o .json personalizado:'
                : 'Import / test a custom .crkwtranslation or .json file:'}
            </label>
            <textarea
              rows={5}
              value={importDraft}
              onChange={e => setImportDraft(e.target.value)}
              className="w-full rounded border border-[#243040] bg-[#070B10] p-2.5 font-mono text-[11px] text-cyan-100 focus:border-cyan-400 focus:outline-none"
            />
            <div className="flex items-center justify-between gap-2">
              <span className="text-[11px] text-emerald-400">{importStatus ?? ''}</span>
              <button
                type="button"
                onClick={handleImportPack}
                className="rounded border border-cyan-500/50 bg-cyan-500/15 px-3 py-1.5 text-xs font-semibold text-cyan-300 hover:bg-cyan-500/25"
              >
                {isEs ? 'Importar paquete de idioma' : 'Import language pack'}
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};
