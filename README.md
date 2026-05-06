# AutoBot - Priston Tale 2026
## Como usar (passo a passo)

### ✅ Requisitos
- Visual Studio Community 2022 (gratuito): https://visualstudio.microsoft.com
  - Durante instalação selecione: ".NET desktop development"
- .NET 6.0 SDK ou superior (incluído com Visual Studio)

---

### 🚀 Abrir e Rodar

1. Extraia a pasta `AutoBot` em qualquer lugar do seu PC
2. Abra o Visual Studio
3. Clique em **"Abrir um projeto ou solução"**
4. Navegue até a pasta `AutoBot` e selecione **AutoBot.csproj**
5. Pressione **F5** (ou clique no botão ▶ verde no topo)
6. O launcher vai abrir — selecione o processo do jogo e clique **▶ Abrir Bot**

> ⚠️ Execute o Visual Studio **como Administrador** para que a leitura de memória funcione.

---

### 📁 Arquivos do Projeto

| Arquivo                  | Função                                                        |
|--------------------------|---------------------------------------------------------------|
| Program.cs               | Ponto de entrada — abre o LauncherForm                       |
| LauncherForm.cs          | Seletor de processo — lista todos os game.exe abertos         |
| BotForm.cs               | Overlay do bot (Auto Attack / Pot / Rebuff + timer)           |
| BotInstance.cs           | Estado isolado de cada personagem (config, memória, engine)   |
| BotManager.cs            | Gerencia múltiplas instâncias simultâneas                     |
| InstanceEngine.cs        | Loop do bot por instância (timers de ataque/pot/rebuff)       |
| InstanceConfigForms.cs   | Janelas de config de Pot e Range por instância                |
| AutoBuffConfigForm.cs    | Janela de seleção de buffs (por instância)                    |
| AutoPotConfigForm.cs     | Janela legada de pot (usada pelo MainBotForm)                 |
| GlobalMemoryConfig.cs    | Endereços de memória globais (valem para todos os bots)       |
| GlobalMemoryConfigForm.cs| Janela para configurar endereços globais                      |
| MemoryExplorerForm.cs    | Explorador de memória em tempo real                           |
| SkillManager.cs          | Tabela de skills e lógica de AutoRebuff                       |
| BotEngine.cs             | Motor legado (usado pelo MainBotForm)                         |
| MemoryReader.cs          | Leitor de memória estático (legado)                           |
| GlobalHotkey.cs          | Hook global de teclado (INSERT / CTRL+INSERT)                 |
| ToggleSwitch.cs          | Controle toggle customizado                                   |
| BarSlider.cs             | Slider visual estilo barra preenchida                         |
| BotConfig.cs             | Configurações globais legadas + enum CharacterClass           |
| GameSkill.cs             | Modelo de skill do jogo                                       |

---

### ⌨️ Teclas de Atalho (durante o jogo)

| Tecla          | Ação                                       |
|----------------|--------------------------------------------|
| INSERT         | Oculta/mostra o overlay do bot             |
| CTRL+INSERT    | Mostra/esconde painel de ferramentas       |

---

### 🔧 Configurar Endereços de Memória

Para que o Auto Pot funcione de verdade, configure os endereços via **Cheat Engine**:

1. No overlay do bot, pressione `CTRL+INSERT` para abrir o painel de ferramentas
2. Clique em **Endereços** → preencha os endereços de HP/MP/RES
3. Clique **Testar** para confirmar que a leitura está correta
4. Clique **Salvar** — os endereços valem para **todos os bots** simultaneamente

---

### 🐛 Correções aplicadas (changelog)

| # | Bug | Correção |
|---|-----|----------|
| 1 | `BotManager` não chamava `inst.Start()` — engine nunca iniciava | Adicionado `inst.Start()` após `form.Show()` |
| 2 | `BotForm.OnCfgRebuff` criava `AutoBuffConfigForm` sem instância — buffs eram salvos no `BotConfig` global, afetando todos os bots | Passa `_inst` para `AutoBuffConfigForm` |
| 3 | `AutoBuffConfigForm` não aceitava instância — lia/salvava estado global compartilhado | Reescrito com sobrecarga `(BotInstance? inst)` |
| 4 | `SkillManager.ProcessAutoRebuff(engine, memory)` usava flag `AutoRebuff` compartilhada entre instâncias | Alterado para receber `InstanceConfig` e checar `ActiveBuffs` por instância |
| 5 | `MemoryExplorerForm(InstanceMemory)` chamava `: this()` que executava `BuildUI()` antes de `_instMem` ser atribuído | Refatorado para método `InitForm()` compartilhado; removido `readonly` desnecessário |
| 6 | `BotForm.CloseBot()` chamava `Stop/Detach/Remove` E depois `Close()` que disparava `OnFormClosed` fazendo tudo de novo | `CloseBot` agora apenas para os timers e chama `Close()`; toda limpeza fica em `OnFormClosed` |
| 7 | `LauncherForm` botão "▶▶ Todos" sem `ForeColor` definido | Adicionado `ForeColor = Color.White` |

---

### ⚠️ Observação
Use apenas em servidores privados que permitam o uso de bots.
