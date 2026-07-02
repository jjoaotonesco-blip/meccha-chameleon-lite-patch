# MECCHA CHAMELEON Lite / Performance Patch

Patch reversivel para reduzir o custo grafico de **MECCHA CHAMELEON** no Windows.

O jogo apresenta o preset `Low` na interface, mas pode guardar varios grupos de qualidade Unreal em niveis altos. Este patch aplica overrides locais de baixo custo para reduzir uso de GPU/VRAM e o excesso de brilho, reflexos e pos-processamento.

> Projeto independente e nao oficial. Nao e afiliado aos criadores ou distribuidores de MECCHA CHAMELEON.

## Download

Descarrega o ZIP pronto a usar na pagina de [Releases](https://github.com/jjoaotonesco-blip/meccha-chameleon-lite-patch/releases/latest).

## Instalacao

1. Abre o jogo uma vez e fecha-o.
2. Extrai o ZIP da release.
3. Executa `Abrir_MECCHA_Lite_Patch.cmd`.
4. Escolhe `1 - Aplicar modo Lite`.
5. Inicia o jogo normalmente pela Steam.

O `.cmd` e o `.ps1` devem permanecer juntos na mesma pasta.

## O que altera

O patch trabalha exclusivamente em:

```text
%LOCALAPPDATA%\Chameleon\Saved\Config\Windows
```

- Render scale em 67%.
- Texturas Low, mip bias 2.5 e pool de streaming de 200 MB.
- Anisotropic filtering desligado.
- Anti-aliasing desligado.
- Sombras desligadas.
- Bloom e motion blur desligados.
- Ambient occlusion / SSAO desligado.
- Reflexos desligados.
- Depth of field, lens flare e volumetric fog desligados.
- Pos-processamento, materiais e detalhe reduzidos.

A resolucao escolhida pelo utilizador e preservada.

## Backup e restauro

Antes de alterar qualquer configuracao, o patch cria automaticamente um backup em:

```text
%LOCALAPPDATA%\Chameleon\MecchaLitePatch\Backups
```

Volta a executar o `.cmd` e escolhe `2 - Restaurar ficheiros originais` para reverter tudo. O ciclo de backup/restauro foi validado por SHA-256.

## Limites de seguranca

O patch **nao**:

- modifica executaveis ou DLLs;
- abre ou altera `.pak`, `.ucas` ou `.utoc`;
- modifica saves;
- interfere com Steam, EOS, rede, licenca, DRM ou anti-cheat;
- instala DLLs, injectores ou processos em background.

Se o jogo estiver aberto, aplicar ou restaurar e bloqueado para evitar ficheiros inconsistentes.

## Detalhes tecnicos

MECCHA CHAMELEON usa **Unreal Engine 5.6**, nao Unity. As opcoes ativas ficam em `GameUserSettings.ini`; os overrides adicionais ficam em `Engine.ini`, na seccao `[SystemSettings]`.

Antes do patch, a configuracao observada tinha valores como:

```ini
sg.AntiAliasingQuality=4
sg.ShadowQuality=4
sg.ReflectionQuality=4
sg.TextureQuality=4
sg.EffectsQuality=4
```

Consulta `RELATORIO_ANALISE.txt` para a analise completa.

## Utilizacao por linha de comandos

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\MECCHA_CHAMELEON_Lite_Patch.ps1 -Action Apply
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\MECCHA_CHAMELEON_Lite_Patch.ps1 -Action Status
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\MECCHA_CHAMELEON_Lite_Patch.ps1 -Action Restore
```

## Licenca

Distribuido sob a licenca MIT. Usa por tua conta e risco; atualizacoes futuras do jogo podem alterar o comportamento das configuracoes Unreal.
