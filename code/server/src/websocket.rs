use std::collections::HashMap;
use std::sync::Arc;
use tokio::sync::{RwLock, mpsc};
use tokio_tungstenite::{accept_async, tungstenite::Message as WsMessage};
use futures_util::{SinkExt, StreamExt};
use serde_json;

use crate::macro_engine::MacroEngine;
use crate::models::{Message, MessageType};

pub struct WebSocketServer {
    port: u16,
    clients: Arc<RwLock<HashMap<String, mpsc::UnboundedSender<Message>>>>,
    macro_engine: Arc<RwLock<MacroEngine>>,
}

impl WebSocketServer {
    pub fn new(macro_engine: Arc<RwLock<MacroEngine>>) -> Self {
        Self {
            port: 8766,
            clients: Arc::new(RwLock::new(HashMap::new())),
            macro_engine,
        }
    }

    pub async fn start(&mut self) -> Result<(), Box<dyn std::error::Error>> {
        use tokio::net::TcpListener;
        
        let addr = format!("0.0.0.0:{}", self.port);
        let listener = TcpListener::bind(&addr).await?;
        
        log::info!("Servidor WebSocket iniciado em {}", addr);

        loop {
            match listener.accept().await {
                Ok((stream, addr)) => {
                    log::info!("Nova conexão de {}", addr);
                    
                    let clients = self.clients.clone();
                    let macro_engine = self.macro_engine.clone();
                    
                    tokio::spawn(async move {
                        if let Err(e) = Self::handle_client(stream, addr, clients, macro_engine).await {
                            log::error!("Erro ao lidar com cliente {}: {}", addr, e);
                        }
                    });
                }
                Err(e) => {
                    log::error!("Erro ao aceitar conexão: {}", e);
                }
            }
        }
    }

    async fn handle_client(
        stream: tokio::net::TcpStream,
        addr: std::net::SocketAddr,
        clients: Arc<RwLock<HashMap<String, mpsc::UnboundedSender<Message>>>>,
        macro_engine: Arc<RwLock<MacroEngine>>,
    ) -> Result<(), Box<dyn std::error::Error>> {
        let ws_stream = accept_async(stream).await?;
        let (mut ws_sender, mut ws_receiver) = ws_stream.split();

        let (tx, mut rx) = mpsc::unbounded_channel::<Message>();
        let client_id = uuid::Uuid::new_v4().to_string();
        
        {
            let mut clients = clients.write().await;
            clients.insert(client_id.clone(), tx);
        }

        // Enviar mensagem de boas-vindas
        let welcome_msg = Message::new(MessageType::Status)
            .with_data("status".to_string(), serde_json::json!("connected"));
        let json = serde_json::to_string(&welcome_msg).unwrap();
        ws_sender.send(WsMessage::Text(json)).await?;

        // Processar mensagens do cliente e enviar respostas diretamente
        let macro_engine_for_send = macro_engine.clone();
        
        while let Some(msg) = ws_receiver.next().await {
            match msg {
                Ok(WsMessage::Text(text)) => {
                    if let Ok(message) = serde_json::from_str::<HashMap<String, serde_json::Value>>(&text) {
                        let response = Self::handle_message_sync(
                            &message,
                            &client_id,
                            &macro_engine_for_send,
                        ).await;
                        
                        if let Some(resp_json) = response {
                            if ws_sender.send(WsMessage::Text(resp_json)).await.is_err() {
                                break;
                            }
                        }
                    }
                }
                Ok(WsMessage::Close(_)) => {
                    break;
                }
                Err(e) => {
                    log::error!("Erro WebSocket: {}", e);
                    break;
                }
                _ => {}
            }
        }

        // Remover cliente ao desconectar
        {
            let mut clients = clients.write().await;
            clients.remove(&client_id);
        }

        log::info!("Cliente {} desconectado", addr);
        Ok(())
    }

    async fn handle_message_sync(
        message: &HashMap<String, serde_json::Value>,
        client_id: &str,
        macro_engine: &Arc<RwLock<MacroEngine>>,
    ) -> Option<String> {
        let message_type = message.get("type")
            .and_then(|v| v.as_str())
            .unwrap_or("");

        match message_type {
            "PAIR" => {
                // TODO: Implementar verificação de PIN
                let response = Message::new(MessageType::PairSuccess);
                Some(serde_json::to_string(&response).unwrap())
            }
            "EXECUTE" => {
                if let Some(button_id) = message.get("buttonId")
                    .and_then(|v| v.as_str()) {
                    
                    let engine = macro_engine.read().await;
                    if let Err(e) = engine.execute_macro(button_id).await {
                        log::error!("Erro ao executar macro {}: {}", button_id, e);
                        
                        let error_msg = Message::new(MessageType::Error)
                            .with_data("error".to_string(), serde_json::json!(e.to_string()));
                        Some(serde_json::to_string(&error_msg).unwrap())
                    } else {
                        let success_msg = Message::new(MessageType::Status)
                            .with_data("status".to_string(), serde_json::json!("executed"));
                        Some(serde_json::to_string(&success_msg).unwrap())
                    }
                } else {
                    None
                }
            }
            _ => {
                log::warn!("Tipo de mensagem desconhecido: {}", message_type);
                None
            }
        }
    }


    pub fn connected_clients_count(&self) -> usize {
        // Nota: Isso requer acesso síncrono, então retornamos 0 por enquanto
        // Em produção, usaríamos um contador atômico
        0
    }
}

