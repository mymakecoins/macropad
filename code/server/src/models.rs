use serde::{Deserialize, Serialize};
use std::collections::HashMap;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub enum ActionType {
    KeyboardShortcut,
    Text,
    SystemCommand,
    Delay,
    NavigateToPage,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Action {
    pub id: String,
    pub action_type: ActionType,
    pub parameters: HashMap<String, serde_json::Value>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ButtonConfig {
    pub id: String,
    pub label: String,
    pub icon_path: Option<String>,
    pub icon_name: Option<String>,
    pub actions: Vec<Action>,
    pub target_page_id: Option<String>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct PageConfig {
    pub id: String,
    pub name: String,
    pub rows: u32,
    pub columns: u32,
    pub buttons: Vec<ButtonConfig>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Profile {
    pub id: String,
    pub name: String,
    pub description: Option<String>,
    pub pages: Vec<PageConfig>,
    pub current_page_id: Option<String>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub enum MessageType {
    Discovery,
    DiscoveryResponse,
    Pair,
    PairSuccess,
    PairFailed,
    Execute,
    Status,
    Error,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Message {
    pub message_type: MessageType,
    pub data: HashMap<String, serde_json::Value>,
}

impl Message {
    pub fn new(message_type: MessageType) -> Self {
        Self {
            message_type,
            data: HashMap::new(),
        }
    }

    pub fn with_data(mut self, key: String, value: serde_json::Value) -> Self {
        self.data.insert(key, value);
        self
    }
}

impl Serialize for MessageType {
    fn serialize<S>(&self, serializer: S) -> Result<S::Ok, S::Error>
    where
        S: serde::Serializer,
    {
        let s = match self {
            MessageType::Discovery => "DISCOVERY",
            MessageType::DiscoveryResponse => "DISCOVERY_RESPONSE",
            MessageType::Pair => "PAIR",
            MessageType::PairSuccess => "PAIR_SUCCESS",
            MessageType::PairFailed => "PAIR_FAILED",
            MessageType::Execute => "EXECUTE",
            MessageType::Status => "STATUS",
            MessageType::Error => "ERROR",
        };
        serializer.serialize_str(s)
    }
}

