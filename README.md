# MECCHA CHAMELEON Lite / Performance Patch

Patch reversivel para reduzir o custo grafico de **MECCHA CHAMELEON** no Windows.

O jogo apresenta o preset `Low` na interface, mas pode guardar varios grupos de qualidade Unreal em niveis altos. Este patch aplica overrides locais de baixo custo para reduzir uso de GPU/VRAM e o excesso de brilho, reflexos e pos-processamento.

> Projeto independente e nao oficial. Nao e afiliado aos criadores ou distribuidores de MECCHA CHAMELEON.

## Download

Descarrega o configurador grafico na pagina de [Releases](https://github.com/jjoaotonesco-blip/meccha-chameleon-lite-patch/releases/latest).

### Configurador GUI v1.1

O novo executavel permite editar e aplicar diretamente:

- escala de renderizacao entre 40% e 100%;
- mip bias e limite de VRAM para texturas;
- distancia de visao e filtro anisotropico;
- anti-aliasing, sombras, bloom, motion blur, AO, reflexos e Lumen;
- depth of field e volumetric fog.

Inclui presets `Ultra Lite`, `Lite` e `Balanced`, estado atual, acesso rapido a pasta de configuracao e restauro do backup original.

O executavel e portatil, nao requer instalacao nem privilegios de administrador. O codigo-fonte encontra-se em `src/MecchaLiteConfigurator.cs`.

## Instalacao

1. Abre o jogo uma vez e fecha-o.
2. Botao direito no ZIP descarregado, abre `Propriedades` e marca `Desbloquear`.
3. Extrai o ZIP da release.
4. Executa `MECCHA_Lite_Configurator_v1.1.exe`.
5. Edita as opcoes ou escolhe um preset e carrega em `Aplicar`.
6. Inicia o jogo normalmente pela Steam.

A versao PowerShell original continua disponivel nas releases anteriores.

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
