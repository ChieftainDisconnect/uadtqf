import {useEffect, useState} from 'react';
import {Banner} from '@astryxdesign/core/Banner';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {Divider} from '@astryxdesign/core/Divider';
import {Grid} from '@astryxdesign/core/Grid';
import {Icon} from '@astryxdesign/core/Icon';
import {NumberInput} from '@astryxdesign/core/NumberInput';
import {SegmentedControl, SegmentedControlItem} from '@astryxdesign/core/SegmentedControl';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {Switch} from '@astryxdesign/core/Switch';
import {Heading, Text} from '@astryxdesign/core/Text';
import {TextInput} from '@astryxdesign/core/TextInput';
import {EnvelopeIcon, PaperAirplaneIcon} from '@heroicons/react/24/outline';
import {PageFrame} from '../components/PageFrame';
import {formatDateTime} from '../format';
import {useLive} from '../live';
import {useStore} from '../store';
import type {AlertSettings, SmtpSecurity} from '../types';

/** The live reading next to a threshold, so the user sees how close the machine already is. */
function LiveReading({kind}: {kind: 'cpu' | 'ram'}) {
  const {metrics} = useLive();
  if (!metrics) return null;
  const value = kind === 'cpu' ? metrics.cpuPercent : metrics.ramTotalBytes ? (metrics.ramUsedBytes / metrics.ramTotalBytes) * 100 : 0;
  return (
    <Text type="supporting" color="secondary" hasTabularNumbers>
      Şu an %{Math.round(value)}
    </Text>
  );
}

const SECURITY_HINT: Record<SmtpSecurity, string> = {
  auto: '465 portunda SSL, diğer portlarda sunucu destekliyorsa STARTTLS kullanılır.',
  ssl: 'Bağlantı baştan şifreli açılır (genelde port 465).',
  starttls: 'Bağlantı açıldıktan sonra şifrelemeye geçilir (genelde port 587).',
  none: 'Şifresiz bağlantı. Parola açık metin gider; yalnızca güvendiğin yerel ağda kullan.',
};

/** E-mail alerts for CPU and memory load, sent through the user's own SMTP account. */
export function AlertsPage() {
  const {settings, saveSettings, sendTestMail, alertStatus} = useStore();
  const [draft, setDraft] = useState<AlertSettings | null>(settings?.alerts ?? null);
  // A typed password replaces the stored one on save; it is never read back from the host.
  const [password, setPassword] = useState('');
  const [clearPassword, setClearPassword] = useState(false);
  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState(false);
  useEffect(() => setDraft(settings?.alerts ?? null), [settings]);
  if (!draft || !settings) return null;

  const set = <K extends keyof AlertSettings>(k: K, v: AlertSettings[K]) => setDraft({...draft, [k]: v});
  const hasPassword = alertStatus?.hasPassword ?? false;
  const passwordChange = password ? password : clearPassword ? '' : undefined;
  const dirty = JSON.stringify(draft) !== JSON.stringify(settings.alerts) || passwordChange !== undefined;
  const missing = (v: string) => (draft.enabled && !v.trim() ? {type: 'error' as const, message: 'Bildirimler açıkken gerekli'} : undefined);

  const save = async () => {
    setSaving(true);
    const ok = await saveSettings({...settings, alerts: draft}, passwordChange);
    setSaving(false);
    if (ok) {
      setPassword('');
      setClearPassword(false);
    }
  };

  const test = async () => {
    setTesting(true);
    await sendTestMail(draft, password || undefined);
    setTesting(false);
  };

  return (
    <PageFrame
      title="Bildirimler"
      description="İşlemci ya da bellek kullanımı belirlediğin eşiği aştığında, kendi e-posta hesabından sana e-posta gönderir."
      actions={
        <>
          <Button
            label="Vazgeç"
            isDisabled={!dirty || saving}
            onClick={() => {
              setDraft(settings.alerts);
              setPassword('');
              setClearPassword(false);
            }}
          />
          <Button label="Kaydet" variant="primary" isDisabled={!dirty} isLoading={saving} onClick={() => void save()} />
        </>
      }>
      <Card padding={5}>
        <HStack gap={4} wrap="wrap" vAlign="center">
          <Icon icon={EnvelopeIcon} color="accent" />
          <StackItem size="fill">
            <VStack gap={1}>
              <Heading level={3}>E-posta bildirimleri</Heading>
              <Text type="supporting" color="secondary">
                {alertStatus?.lastSentAt
                  ? `Son bildirim ${formatDateTime(alertStatus.lastSentAt)} · ${alertStatus.lastSubject ?? ''}`
                  : 'Clearo açıkken (simge durumunda da) çalışır. Uygulama kapalıyken ölçüm yapılmaz.'}
              </Text>
            </VStack>
          </StackItem>
          <Switch label="Bildirimleri aç" value={draft.enabled} onChange={v => set('enabled', v)} />
        </HStack>
      </Card>

      {alertStatus?.lastError && (
        <Banner
          status="error"
          title={`Son bildirim gönderilemedi${alertStatus.lastErrorAt ? ` · ${formatDateTime(alertStatus.lastErrorAt)}` : ''}`}
          description={`${alertStatus.lastError} Ayarları düzeltip deneme e-postası gönder.`}
        />
      )}

      <Grid columns={{minWidth: 360}} gap={4}>
        <Card padding={5}>
          <VStack gap={4}>
            <VStack gap={1}>
              <Heading level={3}>Eşikler</Heading>
              <Text type="supporting" color="secondary">
                Kısa sıçramalar e-posta göndermez: kullanım, aşağıdaki süre boyunca eşiğin üstünde kalmalı.
              </Text>
            </VStack>
            <HStack gap={3} vAlign="center">
              <StackItem size="fill">
                <Switch label="İşlemci" value={draft.cpuEnabled} onChange={v => set('cpuEnabled', v)} />
              </StackItem>
              <LiveReading kind="cpu" />
            </HStack>
            <NumberInput label="İşlemci eşiği" value={draft.cpuThreshold} onChange={v => set('cpuThreshold', v)} min={10} max={100} isIntegerOnly units="%" isDisabled={!draft.cpuEnabled} />
            <Divider />
            <HStack gap={3} vAlign="center">
              <StackItem size="fill">
                <Switch label="Bellek (RAM)" value={draft.ramEnabled} onChange={v => set('ramEnabled', v)} />
              </StackItem>
              <LiveReading kind="ram" />
            </HStack>
            <NumberInput label="Bellek eşiği" value={draft.ramThreshold} onChange={v => set('ramThreshold', v)} min={10} max={100} isIntegerOnly units="%" isDisabled={!draft.ramEnabled} />
            <Divider />
            <NumberInput
              label="Eşiğin üstünde kalma süresi"
              description="Bu süre dolmadan e-posta gitmez"
              value={draft.sustainSeconds}
              onChange={v => set('sustainSeconds', v)}
              min={5}
              max={3600}
              isIntegerOnly
              units="sn"
            />
            <NumberInput
              label="Aynı uyarı en fazla ne sıklıkla gelsin"
              description="Yük sürse bile bu süre geçmeden ikinci e-posta gitmez"
              value={draft.cooldownMinutes}
              onChange={v => set('cooldownMinutes', v)}
              min={1}
              max={1440}
              isIntegerOnly
              units="dk"
            />
          </VStack>
        </Card>

        <Card padding={5}>
          <VStack gap={4}>
            <VStack gap={1}>
              <Heading level={3}>E-posta hesabı (SMTP)</Heading>
              <Text type="supporting" color="secondary">
                Gmail: smtp.gmail.com · 587. Outlook: smtp.office365.com · 587. İki hesapta da normal parola yerine uygulama parolası gerekir.
              </Text>
            </VStack>
            <HStack gap={3} vAlign="start" wrap="wrap">
              <StackItem size="fill">
                <TextInput label="SMTP sunucusu" placeholder="smtp.ornek.com" value={draft.smtpHost} onChange={v => set('smtpHost', v)} status={missing(draft.smtpHost)} />
              </StackItem>
              <NumberInput label="Port" value={draft.smtpPort} onChange={v => set('smtpPort', v)} min={1} max={65535} isIntegerOnly width={120} />
            </HStack>
            <VStack gap={2}>
              <SegmentedControl label="Güvenlik" value={draft.smtpSecurity} onChange={v => set('smtpSecurity', v as SmtpSecurity)} size="sm">
                <SegmentedControlItem value="auto" label="Otomatik" />
                <SegmentedControlItem value="ssl" label="SSL" />
                <SegmentedControlItem value="starttls" label="STARTTLS" />
                <SegmentedControlItem value="none" label="Yok" />
              </SegmentedControl>
              {draft.smtpSecurity === 'none' ? (
                <Banner status="warning" title={SECURITY_HINT.none} />
              ) : (
                <Text type="supporting" color="secondary">
                  {SECURITY_HINT[draft.smtpSecurity]}
                </Text>
              )}
            </VStack>
            <TextInput label="Kullanıcı adı" description="Genelde e-posta adresinin kendisi; giriş istemeyen sunucularda boş bırak" value={draft.smtpUser} onChange={v => set('smtpUser', v)} autoComplete="username" />
            <VStack gap={2}>
              <TextInput
                label="Parola"
                type="password"
                description={
                  clearPassword
                    ? 'Kayıtlı parola kaydedince silinecek'
                    : hasPassword
                      ? 'Kayıtlı parola var; değiştirmek için yenisini yaz'
                      : 'Parola ayarlar dosyasına değil, sistemin güvenli deposuna kaydedilir'
                }
                placeholder={hasPassword && !clearPassword ? '••••••••' : ''}
                value={password}
                onChange={v => {
                  setPassword(v);
                  if (v) setClearPassword(false);
                }}
                autoComplete="new-password"
              />
              {hasPassword && !password && (
                <HStack>
                  <Button label={clearPassword ? 'Parolayı silme' : 'Kayıtlı parolayı sil'} variant="ghost" size="sm" onClick={() => setClearPassword(!clearPassword)} />
                </HStack>
              )}
            </VStack>
            <Divider />
            <HStack gap={3} wrap="wrap">
              <StackItem size="fill">
                <TextInput label="Gönderen adresi" type="email" placeholder="bildirim@ornek.com" value={draft.fromAddress} onChange={v => set('fromAddress', v)} status={missing(draft.fromAddress)} />
              </StackItem>
              <StackItem size="fill">
                <TextInput label="Gönderen adı" value={draft.fromName} onChange={v => set('fromName', v)} />
              </StackItem>
            </HStack>
            <TextInput
              label="Alıcı adresi"
              description="Birden fazla adresi virgülle ayır"
              type="email"
              placeholder="sen@ornek.com"
              value={draft.toAddress}
              onChange={v => set('toAddress', v)}
              status={missing(draft.toAddress)}
            />
            <HStack gap={3} vAlign="center" wrap="wrap">
              <Button
                label="Deneme e-postası gönder"
                icon={<Icon icon={PaperAirplaneIcon} size="sm" />}
                isLoading={testing}
                isDisabled={!draft.smtpHost || !draft.fromAddress || !draft.toAddress}
                onClick={() => void test()}
              />
              <Text type="supporting" color="secondary">
                Ekrandaki ayarlarla gönderir; kaydetmen gerekmez.
              </Text>
            </HStack>
          </VStack>
        </Card>
      </Grid>
    </PageFrame>
  );
}
