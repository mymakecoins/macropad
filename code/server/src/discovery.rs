// Imports removidos - não utilizados diretamente
use std::sync::Arc;
use tokio::sync::RwLock;
use uuid::Uuid;
use rand::Rng;

pub struct DiscoveryService {
    server_id: String,
    server_name: String,
    discovery_port: u16,
    websocket_port: u16,
    pairing_pins: Arc<RwLock<std::collections::HashMap<String, (String, std::time::Instant)>>>,
}

impl DiscoveryService {
    pub fn new() -> Self {
        Self {
            server_id: Uuid::new_v4().to_string(),
            server_name: format!("Macro Pad Server ({})", 
                std::env::var("COMPUTERNAME")
                    .or_else(|_| std::env::var("HOSTNAME"))
                    .unwrap_or_else(|_| "Unknown".to_string())),
            discovery_port: 8765,
            websocket_port: 8766,
            pairing_pins: Arc::new(RwLock::new(std::collections::HashMap::new())),
        }
    }

    pub fn server_id(&self) -> &str {
        &self.server_id
    }

    pub fn server_name(&self) -> &str {
        &self.server_name
    }

    pub fn websocket_port(&self) -> u16 {
        self.websocket_port
    }

    pub fn generate_pairing_pin(&self) -> String {
        let pin: String = (0..6)
            .map(|_| rand::thread_rng().gen_range(0..10).to_string())
            .collect();
        
        let mut pins = tokio::runtime::Handle::current()
            .block_on(self.pairing_pins.write());
        
        pins.insert(pin.clone(), (Uuid::new_v4().to_string(), 
            std::time::Instant::now()));
        
        // Limpar PINs expirados (mais de 5 minutos)
        pins.retain(|_, (_, time)| time.elapsed().as_secs() < 300);
        
        pin
    }

    pub async fn start(&mut self) -> Result<(), Box<dyn std::error::Error>> {
        use tokio::net::UdpSocket;
        
        let socket = UdpSocket::bind(format!("0.0.0.0:{}", self.discovery_port)).await?;
        socket.set_broadcast(true)?;

        log::info!("Serviço de descoberta iniciado na porta {}", self.discovery_port);

        let mut buf = [0; 1024];
        let server_id = self.server_id.clone();
        let server_name = self.server_name.clone();
        let websocket_port = self.websocket_port;
        
        loop {
            match socket.recv_from(&mut buf).await {
                Ok((size, addr)) => {
                    let message = String::from_utf8_lossy(&buf[..size]);
                    
                    if message == "MACRO_PAD_DISCOVERY" {
                        let local_ip = self.get_local_ip()?;
                        let response = serde_json::json!({
                            "type": "DISCOVERY_RESPONSE",
                            "server": {
                                "id": server_id,
                                "name": server_name,
                                "ip": local_ip,
                                "port": websocket_port,
                            }
                        });

                        let response_bytes = response.to_string().into_bytes();
                        if let Err(e) = socket.send_to(&response_bytes, addr).await {
                            log::error!("Erro ao enviar resposta: {}", e);
                        } else {
                            log::debug!("Resposta de descoberta enviada para {}", addr);
                        }
                    }
                }
                Err(e) => {
                    log::error!("Erro ao receber mensagem UDP: {}", e);
                }
            }
        }
    }

    fn get_local_ip(&self) -> Result<String, Box<dyn std::error::Error>> {
        use std::net::UdpSocket;
        let socket = UdpSocket::bind("0.0.0.0:0")?;
        socket.connect("8.8.8.8:80")?;
        let local_addr = socket.local_addr()?;
        Ok(local_addr.ip().to_string())
    }
}

