// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
import {useEffect, useState} from 'react';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {Grid} from '@astryxdesign/core/Grid';
import {Icon} from '@astryxdesign/core/Icon';
import {NumberInput} from '@astryxdesign/core/NumberInput';
import {SegmentedControl, SegmentedControlItem} from '@astryxdesign/core/SegmentedControl';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {Switch} from '@astryxdesign/core/Switch';
import {Heading, Text} from '@astryxdesign/core/Text';
import {ComputerDesktopIcon, MoonIcon, SunIcon} from '@heroicons/react/24/outline';
import {PageFrame} from '../components/PageFrame';
import {useStore} from '../store';
import {useThemeMode} from '../themeMode';
import type {AppSettings, ThemeMode} from '../types';

function PathList({title, paths, onAdd, onRemove, empty}: {title: string; paths: string[]; onAdd: () => void; onRemove: (p: string) => void; empty: string}) {
  return (
    <Card padding={5}>
      <VStack gap={3}>
        <HStack hAlign="between" vAlign="center">
          <Heading level={3}>{title}</Heading>
          <Button label="Klasör ekle" variant="ghost" size="sm" onClick={onAdd} />
        </HStack>
        {paths.length === 0 && (
          <Text type="supporting" color="secondary">
            {empty}
          </Text>
        )}
        {paths.map(p => (
          <HStack key={p} gap={2} vAlign="center">
            <StackItem size="fill">
              <Text type="code" maxLines={1}>
                {p}
              </Text>
            </StackItem>
            <Button label="Kaldır" variant="ghost" size="sm" onClick={() => onRemove(p)} />
          </HStack>
        ))}
      </VStack>
    </Card>
  );
}

export function SettingsPage() {
  const {settings, saveSettings, pickFolder, setTheme} = useStore();
  const {mode} = useThemeMode();
  const [draft, setDraft] = useState<AppSettings | null>(settings);
  const [saving, setSaving] = useState(false);
  useEffect(() => setDraft(settings), [settings]);
  if (!draft) return null;

  const set = <K extends keyof AppSettings>(k: K, v: AppSettings[K]) => setDraft({...draft, [k]: v});
  const add = async (k: 'scanRoots' | 'excludedPaths') => {
    const p = await pickFolder();
    if (p && !draft[k].includes(p)) set(k, [...draft[k], p]);
  };
  const dirty = settings !== null && JSON.stringify({...draft, theme: settings.theme, alerts: settings.alerts}) !== JSON.stringify(settings);

  return (
    <PageFrame
      title="Kurallar & ayarlar"
      description="Neyin, nerede, ne zaman temizleneceğini buradan belirlersin."
      actions={
        <>
          <Button label="Vazgeç" isDisabled={!dirty || saving} onClick={() => setDraft(settings)} />
          <Button
            label="Kaydet"
            variant="primary"
            isDisabled={!dirty}
            isLoading={saving}
            onClick={async () => {
              if (!settings) return;
              setSaving(true);
              // Alerts have their own page; keep the saved ones so this page never overwrites them.
              await saveSettings({...draft, theme: settings.theme, alerts: settings.alerts});
              setSaving(false);
            }}
          />
        </>
      }>
      <Card padding={5}>
        <HStack gap={4} wrap="wrap" vAlign="center">
          <StackItem size="fill">
            <VStack gap={1}>
              <Heading level={3}>Görünüm</Heading>
              <Text type="supporting" color="secondary">
                Sistem seçiliyken Windows'un açık/koyu ayarını izler. Değişiklik hemen uygulanır.
              </Text>
            </VStack>
          </StackItem>
          <SegmentedControl label="Tema" value={mode} onChange={v => void setTheme(v as ThemeMode)}>
            <SegmentedControlItem value="light" label="Açık" icon={<Icon icon={SunIcon} size="sm" />} />
            <SegmentedControlItem value="dark" label="Koyu" icon={<Icon icon={MoonIcon} size="sm" />} />
            <SegmentedControlItem value="system" label="Sistem" icon={<Icon icon={ComputerDesktopIcon} size="sm" />} />
          </SegmentedControl>
        </HStack>
      </Card>

      <Grid columns={{minWidth: 360}} gap={4}>
        <PathList
          title="Taranacak konumlar"
          paths={draft.scanRoots}
          empty="Henüz konum yok. Projelerinin bulunduğu klasörü ekle."
          onAdd={() => void add('scanRoots')}
          onRemove={p => set('scanRoots', draft.scanRoots.filter(x => x !== p))}
        />
        <PathList
          title="Hariç tutulanlar"
          paths={draft.excludedPaths}
          empty="Bu klasörlerin içine hiç girilmez."
          onAdd={() => void add('excludedPaths')}
          onRemove={p => set('excludedPaths', draft.excludedPaths.filter(x => x !== p))}
        />
        <PathList
          title="Korunan projeler"
          paths={draft.protectedPaths}
          empty="Build artıkları sayfasında Koru dediğin projeler burada listelenir; hiç seçilmezler."
          onAdd={async () => {
            const p = await pickFolder();
            if (p && !draft.protectedPaths.includes(p)) set('protectedPaths', [...draft.protectedPaths, p]);
          }}
          onRemove={p => set('protectedPaths', draft.protectedPaths.filter(x => x !== p))}
        />
      </Grid>

      <Grid columns={{minWidth: 360}} gap={4}>
        <Card padding={5}>
          <VStack gap={4}>
            <Heading level={3}>Eşikler</Heading>
            <Text type="supporting" color="secondary">
              Son commit, son build ya da son dosya değişikliğinden hangisi daha yeniyse o sayılır.
            </Text>
            <NumberInput label="Proje kaç gün dokunulmazsa eski sayılsın" value={draft.staleDays} onChange={v => set('staleDays', v)} min={1} max={3650} isIntegerOnly units="gün" />
            <NumberInput label="Karantina süresi" description="Sonra kalıcı silinir" value={draft.quarantineDays} onChange={v => set('quarantineDays', v)} min={1} max={365} isIntegerOnly units="gün" />
            <NumberInput label="Masaüstünde dokunulmayacak son değişiklik" value={draft.desktopRecentDays} onChange={v => set('desktopRecentDays', v)} min={0} max={3650} isIntegerOnly units="gün" />
            <NumberInput label="Büyük indirmeler için silme önerisi" value={draft.oldDownloadDays} onChange={v => set('oldDownloadDays', v)} min={7} max={3650} isIntegerOnly units="gün" />
            <NumberInput label="Arşiv ve log dosyaları kaç günden eskiyse klasörlensin" value={draft.archiveAgeDays} onChange={v => set('archiveAgeDays', v)} min={1} max={3650} isIntegerOnly units="gün" />
          </VStack>
        </Card>
        <Card padding={5}>
          <VStack gap={4}>
            <Heading level={3}>NuGet</Heading>
            <Switch label="Her paketin en yeni sürümünü koru" value={draft.nuGetKeepLatest} onChange={v => set('nuGetKeepLatest', v)} />
            <NumberInput label="Son kaç günde inen sürümlere dokunulmasın" value={draft.nuGetRecentDays} onChange={v => set('nuGetRecentDays', v)} min={0} max={3650} isIntegerOnly units="gün" />
            <Text type="supporting" color="secondary">
              Kullanım, taranan .NET projelerinin obj/project.assets.json dosyalarından okunur.
            </Text>
          </VStack>
        </Card>
      </Grid>
    </PageFrame>
  );
}
