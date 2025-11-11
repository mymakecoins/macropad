# Exemplo de Tela Principal - Macro Pad Virtual

## Visão Geral

Este documento apresenta os exemplos visuais da **tela principal** do aplicativo Macro Pad Virtual, demonstrando a interface do usuário em conformidade com as diretrizes do **Material Design 3**.

## Características da Interface

### Estrutura da Tela

A tela principal foi projetada seguindo os princípios do Material Design 3 e contempla os seguintes elementos:

**Top App Bar (Barra Superior)**
A barra superior apresenta o título do perfil ativo ("Streaming Profile") com um botão de navegação à esquerda e um menu de opções à direita. A cor de destaque utiliza a paleta primária do Material Design 3, criando uma hierarquia visual clara.

**Indicador de Conexão**
Logo abaixo da barra superior, um indicador de status exibe "Connected to PC" com um ícone verde, fornecendo feedback visual imediato sobre o estado da conexão com o computador. Este elemento é essencial para que o usuário saiba se o sistema está pronto para uso.

**Grid de Macros (4x3)**
O componente principal da tela é um grid configurável de botões, neste exemplo apresentado em formato 4x3 (4 colunas por 3 linhas). Cada botão é implementado como um **Card** elevado do Material Design 3, com cantos arredondados e sombras sutis que criam profundidade.

Cada card contém:
- Um **ícone colorido** representando a função da macro
- Um **label descritivo** abaixo do ícone
- Espaçamento consistente seguindo o sistema de grid do M3

**Bottom Navigation Bar (Barra de Navegação Inferior)**
A navegação inferior apresenta três seções principais:
- **Grid:** Visualização do grid de macros (tela atual)
- **Profiles:** Gerenciamento de perfis
- **Settings:** Configurações do aplicativo

### Exemplo de Perfil: Streaming

Os exemplos gerados demonstram um **perfil de streaming**, caso de uso identificado como uma das principais personas do produto. As macros incluídas são:

| Macro | Função | Ícone |
|-------|--------|-------|
| **Start Stream** | Iniciar transmissão ao vivo | Play (triângulo) |
| **Stop Stream** | Parar transmissão | Stop (quadrado) |
| **Scene 1** | Alternar para cena 1 | Câmera de vídeo |
| **Mute Mic** | Silenciar/ativar microfone | Microfone |
| **Sound Effect** | Reproduzir efeito sonoro | Alto-falante |
| **Chat** | Abrir janela de chat | Mensagem |
| **BRB Screen** | Ativar tela "Be Right Back" | Relógio |
| **End Stream** | Encerrar transmissão | Power |
| **Settings** | Acessar configurações | Engrenagem |

### Temas Claro e Escuro

Ambas as versões (light e dark) foram geradas para demonstrar a **adaptabilidade do design** conforme as preferências do usuário e do sistema operacional.

**Tema Claro:**
- Fundo branco/cinza muito claro
- Cards brancos com sombras suaves
- Texto em tons escuros para máximo contraste
- Ícones coloridos com paleta vibrante

**Tema Escuro:**
- Fundo em tons de cinza escuro/preto
- Cards elevados em tons de cinza médio
- Texto em tons claros para legibilidade
- Ícones coloridos ajustados para o modo escuro
- Redução de brilho geral para conforto visual

### Princípios do Material Design 3 Aplicados

**Elevação e Profundidade**
Os cards utilizam sombras e elevação para criar hierarquia visual, indicando que são elementos interativos e clicáveis.

**Espaçamento e Respiração**
O grid mantém espaçamento consistente entre os elementos (padding e margin), seguindo o sistema de 8dp do Material Design.

**Tipografia**
A hierarquia tipográfica é clara, com o título do perfil em destaque e os labels dos botões em tamanho legível.

**Cores Dinâmicas**
Cada ícone utiliza cores da paleta do Material You, permitindo personalização futura baseada no wallpaper do usuário.

**Feedback Visual**
Os cards são projetados para fornecer feedback tátil e visual ao serem pressionados (ripple effect), embora isso não seja visível nas imagens estáticas.

## Conformidade com os Requisitos

Esta interface atende aos seguintes requisitos especificados no DRS:

- **RF07-RF10:** Grid configurável com títulos e ícones personalizáveis
- **RF06:** Indicador visual claro de status de conexão
- **RNF05:** Interface responsiva adaptável a diferentes tamanhos de tela
- **RNF04:** Design intuitivo que permite uso imediato sem necessidade de manual

## Próximos Passos

Com base nestes exemplos visuais, a equipe de desenvolvimento pode:

1. Implementar os componentes do Material Design 3 no Flutter
2. Criar as animações e transições entre estados
3. Desenvolver as telas de edição de macros mantendo a mesma linguagem visual
4. Implementar o sistema de temas dinâmicos
5. Testar a usabilidade com usuários reais

---

**Nota:** Estes são exemplos conceituais para guiar o desenvolvimento. A implementação final pode incluir ajustes baseados em testes de usabilidade e feedback dos usuários.
