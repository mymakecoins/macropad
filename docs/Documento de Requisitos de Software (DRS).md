# Documento de Requisitos de Software (DRS)

## Projeto: Macro Pad Virtual

**Versão:** 1.0
**Data:** 10 de Novembro de 2025
**Autor:** Manus AI (atuando como Analista de Requisitos Sênior)

---

### Sumário
1. [Introdução](#1-introdução)
   1.1. [Propósito](#11-propósito)
   1.2. [Escopo do Produto](#12-escopo-do-produto)
   1.3. [Definições, Acrônimos e Abreviações](#13-definições-acrônimos-e-abreviações)
2. [Descrição Geral](#2-descrição-geral)
   2.1. [Perspectiva do Produto](#21-perspectiva-do-produto)
   2.2. [Funções do Produto](#22-funções-do-produto)
   2.3. [Características dos Usuários](#23-características-dos-usuários)
   2.4. [Restrições Gerais](#24-restrições-gerais)
3. [Requisitos Funcionais (RF)](#3-requisitos-funcionais-rf)
   3.1. [Gerenciamento de Conexão](#31-gerenciamento-de-conexão)
   3.2. [Configuração de Layout (Grid)](#32-configuração-de-layout-grid)
   3.3. [Configuração de Ações (Macros)](#33-configuração-de-ações-macros)
   3.4. [Execução de Ações](#34-execução-de-ações)
   3.5. [Gerenciamento de Perfis e Páginas](#35-gerenciamento-de-perfis-e-páginas)
4. [Requisitos Não-Funcionais (RNF)](#4-requisitos-não-funcionais-rnf)
   4.1. [Desempenho](#41-desempenho)
   4.2. [Usabilidade](#42-usabilidade)
   4.3. [Confiabilidade](#43-confiabilidade)
   4.4. [Segurança](#44-segurança)
   4.5. [Compatibilidade](#45-compatibilidade)
5. [Requisitos de Interface Externa](#5-requisitos-de-interface-externa)
   5.1. [Interface do Usuário (UI)](#51-interface-do-usuário-ui)
   5.2. [Interface de Comunicação](#52-interface-de-comunicação)

---

### 1. Introdução

#### 1.1. Propósito
Este Documento de Requisitos de Software (DRS) especifica os requisitos funcionais e não-funcionais para a versão 1.0 do produto **Macro Pad Virtual**. O objetivo deste documento é servir como um guia claro e inequívoco para as equipes de design, desenvolvimento e testes, garantindo que o produto final atenda às necessidades dos usuários e aos objetivos do projeto.

#### 1.2. Escopo do Produto
O Macro Pad Virtual é um sistema composto por um **Aplicativo Cliente** (executado em dispositivos móveis iOS e Android) e um **Aplicativo Servidor** (executado em computadores desktop Windows, macOS e Linux). O sistema permite que o usuário utilize seu dispositivo móvel como uma interface de controle para executar macros e atalhos no computador. A comunicação entre os aplicativos cliente e servidor ocorrerá exclusivamente através de uma rede local (Wi-Fi), exigindo que ambos os dispositivos estejam conectados ao mesmo roteador.

**Fora do escopo para a versão 1.0:**
- Comunicação via internet ou nuvem.
- Sincronização de configurações entre múltiplos dispositivos.
- Marketplace de plugins ou perfis.
- Funcionalidades de automação condicional (baseadas em aplicação ativa).

#### 1.3. Definições, Acrônimos e Abreviações

| Termo | Definição |
|---|---|
| **DRS** | Documento de Requisitos de Software |
| **Cliente** | Aplicativo executado no dispositivo móvel (smartphone/tablet) |
| **Servidor** | Aplicativo executado no computador desktop/laptop |
| **Macro** | Uma sequência de uma ou mais ações pré-configuradas |
| **Ação** | Uma operação unitária, como pressionar uma tecla ou inserir um texto |
| **Grid** | A grade de botões exibida na tela principal do Cliente |
| **Perfil** | Um conjunto de configurações de layout e macros, associado a um caso de uso |
| **Página** | Uma sub-tela dentro de um perfil, contendo um grid de botões |
| **MVP** | Produto Mínimo Viável (Minimum Viable Product) |
| **UI/UX** | Interface do Usuário / Experiência do Usuário |
| **UDP** | User Datagram Protocol |
| **TCP/IP** | Transmission Control Protocol/Internet Protocol |

### 2. Descrição Geral

#### 2.1. Perspectiva do Produto
O produto é uma solução de software independente que substitui a necessidade de um dispositivo de hardware dedicado. Ele se integra ao sistema operacional do computador para simular entradas de teclado e executar comandos, mas não depende de nenhum outro software para sua funcionalidade principal.

#### 2.2. Funções do Produto
As principais funções do sistema são:
- Estabelecer uma conexão segura entre o dispositivo móvel e o computador.
- Permitir a criação e personalização de layouts de botões no aplicativo móvel.
- Permitir a atribuição de sequências de ações (macros) a cada botão.
- Transmitir comandos do Cliente para o Servidor em tempo real.
- Executar as macros correspondentes no computador.

#### 2.3. Características dos Usuários
O público-alvo é composto por usuários com conhecimento intermediário a avançado de informática, que buscam otimizar seus fluxos de trabalho. As principais personas são:
- **Criadores de Conteúdo/Streamers:** Necessitam de controle rápido sobre softwares de transmissão.
- **Designers e Editores:** Utilizam atalhos complexos em softwares de criação.
- **Desenvolvedores:** Automatizam tarefas de compilação, teste e versionamento.
- **Profissionais de Produtividade:** Otimizam tarefas repetitivas em ambientes de escritório.

#### 2.4. Restrições Gerais
- O desenvolvimento do Cliente deve ser feito utilizando uma tecnologia multiplataforma (ex: React Native, Flutter).
- O desenvolvimento do Servidor deve ser feito utilizando uma tecnologia multiplataforma (ex: Electron, Tauri).
- A comunicação deve ser otimizada para baixa latência e ocorrer exclusivamente em rede local.
- O Servidor deve solicitar as permissões de acessibilidade necessárias do sistema operacional de forma explícita durante a instalação ou primeira execução.

### 3. Requisitos Funcionais (RF)

#### 3.1. Gerenciamento de Conexão
- **RF01:** O Servidor deve ser detectável na rede local pelo Cliente. A descoberta automática via broadcast UDP deve ser a principal forma de conexão.
- **RF02:** O Cliente deve exibir uma lista de Servidores disponíveis na rede para o usuário selecionar.
- **RF03:** Como método alternativo, o usuário deve poder se conectar manualmente inserindo o endereço IP do Servidor.
- **RF04:** O primeiro pareamento entre um Cliente e um Servidor deve ser autenticado através de um PIN de curta duração exibido na tela do Servidor e inserido no Cliente.
- **RF05:** Após um pareamento bem-sucedido, o Cliente e o Servidor devem se reconectar automaticamente sempre que estiverem na mesma rede.
- **RF06:** O Cliente deve exibir um indicador visual claro do status da conexão (Conectado, Desconectado, Conectando).

#### 3.2. Configuração de Layout (Grid)
- **RF07:** O Cliente deve permitir que o usuário crie e edite um grid de botões.
- **RF08:** O usuário deve poder definir as dimensões do grid (ex: 4x3, 5x4, etc.), com um mínimo de 2x2 e um máximo de 8x6 para a versão MVP.
- **RF09:** Para cada botão no grid, o usuário deve poder definir um título (label) e um ícone.
- **RF10:** O sistema deve fornecer uma biblioteca de ícones pré-definidos. O usuário também deve poder fazer upload de imagens da galeria do seu dispositivo para usar como ícones.

#### 3.3. Configuração de Ações (Macros)
- **RF11:** O usuário deve poder associar uma ou mais ações a cada botão do grid.
- **RF12:** O sistema deve suportar os seguintes tipos de ações no MVP:
    - **Atalho de Teclado:** Simular o pressionamento de uma única tecla ou uma combinação de teclas (ex: `Ctrl` + `Shift` + `V`).
    - **Texto:** Inserir um bloco de texto pré-definido no campo ativo do computador.
    - **Comando do Sistema:** Executar um comando de terminal ou abrir uma aplicação.
    - **Pausa (Delay):** Aguardar por um tempo determinado (em milissegundos) entre ações.
- **RF13:** O Cliente deve fornecer uma interface intuitiva para o usuário encadear múltiplas ações em uma única macro.

#### 3.4. Execução de Ações
- **RF14:** Ao pressionar um botão no Cliente, o comando correspondente deve ser enviado ao Servidor.
- **RF15:** O Servidor deve receber o comando e executar a macro associada no computador.
- **RF16:** O Cliente deve fornecer feedback visual (ex: animação de pressionamento) quando um botão é tocado.

#### 3.5. Gerenciamento de Perfis e Páginas
- **RF17:** O usuário deve poder criar múltiplos perfis. Cada perfil representa um conjunto completo de configurações de grid e macros.
- **RF18:** Dentro de um perfil, o usuário deve poder criar múltiplas páginas, permitindo a organização hierárquica de macros.
- **RF19:** Um botão no grid deve poder ser configurado com uma ação especial de "Navegar para Página", permitindo a criação de "pastas" de macros.

### 4. Requisitos Não-Funcionais (RNF)

#### 4.1. Desempenho
- **RNF01:** A latência de ponta-a-ponta (do toque no Cliente até a execução no Servidor) em uma rede Wi-Fi estável (802.11n ou superior) deve ser inferior a 50 milissegundos (ms).
- **RNF02:** O consumo de CPU do Servidor em estado ocioso (conectado, mas sem receber comandos) deve ser inferior a 2% em um processador moderno (ex: Intel Core i5 de 8ª geração ou equivalente).
- **RNF03:** O consumo de bateria do Cliente deve ser mínimo, não devendo impactar significativamente a autonomia do dispositivo durante o uso normal.

#### 4.2. Usabilidade
- **RNF04:** Um novo usuário deve ser capaz de conectar o Cliente ao Servidor e criar sua primeira macro funcional em menos de 5 minutos, sem a necessidade de consultar um manual.
- **RNF05:** A interface do Cliente deve ser responsiva e adaptar-se a diferentes tamanhos e orientações de tela (smartphones e tablets).
- **RNF06:** O sistema deve fornecer feedback claro e imediato para as ações do usuário (ex: sucesso ou falha na execução de uma macro).

#### 4.3. Confiabilidade
- **RNF07:** O sistema deve ter uma taxa de sucesso na execução de comandos superior a 99.9% em condições de rede estáveis.
- **RNF08:** O Servidor deve ser executado em segundo plano (system tray/menu bar) e reiniciar automaticamente com o sistema operacional, se configurado pelo usuário.
- **RNF09:** Em caso de perda de conexão, o Cliente deve tentar se reconectar automaticamente ao Servidor a cada 10 segundos por um período de 5 minutos antes de parar.

#### 4.4. Segurança
- **RNF10:** Toda a comunicação entre Cliente e Servidor deve ser restrita à rede local. Nenhuma porta deve ser exposta à internet.
- **RNF11:** O pareamento inicial via PIN (RF04) deve proteger contra a conexão de dispositivos não autorizados na mesma rede.
- **RNF12:** O Servidor deve alertar o usuário e solicitar confirmação se um comando tentar executar uma ação potencialmente destrutiva (ex: `rm -rf /`).

#### 4.5. Compatibilidade
- **RNF13:** O Aplicativo Cliente deve ser compatível com iOS 13.0+ e Android 8.0+.
- **RNF14:** O Aplicativo Servidor deve ser compatível com Windows 10 (64-bit)+, macOS 10.14 (Mojave)+, e Ubuntu 20.04+.

### 5. Requisitos de Interface Externa

#### 5.1. Interface do Usuário (UI)
- A interface deve seguir um design moderno, limpo e intuitivo.
- A paleta de cores deve incluir um modo claro e um modo escuro (dark mode) para se adaptar às preferências do usuário e do sistema.
- As fontes e os ícones devem ser claros e legíveis em todos os tamanhos de tela suportados.

#### 5.2. Interface de Comunicação
- A comunicação entre Cliente e Servidor será realizada via WebSockets sobre TCP/IP.
- As mensagens trocadas devem seguir um formato estruturado, como JSON.
- A descoberta de dispositivos será realizada via broadcast de pacotes UDP na porta configurada (padrão: 8765).
