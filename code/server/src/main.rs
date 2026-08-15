#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

mod discovery;
mod websocket;
mod macro_engine;
mod models;

use tauri::Manager;
use std::sync::Arc;
use tokio::sync::RwLock;

use discovery::DiscoveryService;
use websocket::WebSocketServer;
use macro_engine::MacroEngine;

#[derive(Clone)]
struct AppState {
    discovery: Arc<RwLock<DiscoveryService>>,
    websocket: Arc<RwLock<WebSocketServer>>,
    macro_engine: Arc<RwLock<MacroEngine>>,
}

fn main() {
    env_logger::init();

    tauri::Builder::default()
        .setup(|app| {
            let window = app.get_window("main").unwrap();
            
            // Inicializar serviços
            let discovery = Arc::new(RwLock::new(DiscoveryService::new()));
            let macro_engine = Arc::new(RwLock::new(MacroEngine::new()));
            let websocket = Arc::new(RwLock::new(WebSocketServer::new(
                macro_engine.clone(),
            )));

            let app_state = AppState {
                discovery: discovery.clone(),
                websocket: websocket.clone(),
                macro_engine: macro_engine.clone(),
            };

            app.manage(app_state);

            // Iniciar serviços em background
            let discovery_clone = discovery.clone();
            let websocket_clone = websocket.clone();
            
            tauri::async_runtime::spawn(async move {
                // Iniciar descoberta UDP
                if let Err(e) = discovery_clone.write().await.start().await {
                    log::error!("Erro ao iniciar descoberta: {}", e);
                }

                // Iniciar servidor WebSocket
                if let Err(e) = websocket_clone.write().await.start().await {
                    log::error!("Erro ao iniciar WebSocket: {}", e);
                }
            });

            // Esconder janela inicialmente (rodar em background)
            window.hide().unwrap();

            Ok(())
        })
        .invoke_handler(tauri::generate_handler![
            get_server_info,
            get_connection_status,
            generate_pairing_pin,
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}

#[tauri::command]
async fn get_server_info(state: tauri::State<'_, AppState>) -> Result<serde_json::Value, String> {
    let discovery = state.discovery.read().await;
    Ok(serde_json::json!({
        "id": discovery.server_id(),
        "name": discovery.server_name(),
        "port": discovery.websocket_port(),
    }))
}

#[tauri::command]
async fn get_connection_status(state: tauri::State<'_, AppState>) -> Result<serde_json::Value, String> {
    let websocket = state.websocket.read().await;
    Ok(serde_json::json!({
        "connected_clients": websocket.connected_clients_count(),
    }))
}

#[tauri::command]
async fn generate_pairing_pin(state: tauri::State<'_, AppState>) -> Result<String, String> {
    let discovery = state.discovery.read().await;
    Ok(discovery.generate_pairing_pin())
}

