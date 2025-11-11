use std::collections::HashMap;
use rdev::{simulate, Key, Event, EventType};
use std::time::Duration;
use tokio::time::sleep;

use crate::models::{Action, ActionType, ButtonConfig, PageConfig, Profile};

pub struct MacroEngine {
    profiles: HashMap<String, Profile>,
    current_profile_id: Option<String>,
}

impl MacroEngine {
    pub fn new() -> Self {
        Self {
            profiles: HashMap::new(),
            current_profile_id: None,
        }
    }

    pub async fn execute_macro(&self, button_id: &str) -> Result<(), Box<dyn std::error::Error>> {
        // Encontrar o botão no perfil atual
        let profile = self.get_current_profile()?;
        let page = profile.pages.iter()
            .find(|p| p.id == profile.current_page_id.as_ref().unwrap_or(&String::new()))
            .ok_or("Página não encontrada")?;
        
        let button = page.buttons.iter()
            .find(|b| b.id == button_id)
            .ok_or("Botão não encontrado")?;

        // Executar todas as ações do botão
        for action in &button.actions {
            self.execute_action(action).await?;
        }

        Ok(())
    }

    async fn execute_action(&self, action: &Action) -> Result<(), Box<dyn std::error::Error>> {
        match action.action_type {
            ActionType::KeyboardShortcut => {
                self.execute_keyboard_shortcut(action).await?;
            }
            ActionType::Text => {
                self.execute_text(action).await?;
            }
            ActionType::SystemCommand => {
                self.execute_system_command(action).await?;
            }
            ActionType::Delay => {
                self.execute_delay(action).await?;
            }
            ActionType::NavigateToPage => {
                // Navegação é tratada no cliente
            }
        }
        Ok(())
    }

    async fn execute_keyboard_shortcut(&self, action: &Action) -> Result<(), Box<dyn std::error::Error>> {
        if let Some(keys) = action.parameters.get("keys")
            .and_then(|v| v.as_array()) {
            
            // Pressionar teclas modificadoras primeiro
            let mut modifiers: Vec<Key> = Vec::new();
            let mut main_key: Option<Key> = None;

            for key_str in keys.iter().filter_map(|v| v.as_str()) {
                let key = self.parse_key(key_str)?;
                match key {
                    Key::ControlLeft | Key::ControlRight |
                    Key::ShiftLeft | Key::ShiftRight |
                    Key::AltLeft | Key::AltRight |
                    Key::MetaLeft | Key::MetaRight => {
                        modifiers.push(key);
                    }
                    _ => {
                        main_key = Some(key);
                    }
                }
            }

            // Pressionar modificadores
            for modifier in &modifiers {
                simulate(&EventType::KeyPress(*modifier))?;
            }

            // Pressionar tecla principal
            if let Some(key) = main_key {
                simulate(&EventType::KeyPress(key))?;
                sleep(Duration::from_millis(10)).await;
                simulate(&EventType::KeyRelease(key))?;
            }

            // Soltar modificadores
            for modifier in modifiers.iter().rev() {
                sleep(Duration::from_millis(10)).await;
                simulate(&EventType::KeyRelease(*modifier))?;
            }
        }

        Ok(())
    }

    async fn execute_text(&self, action: &Action) -> Result<(), Box<dyn std::error::Error>> {
        if let Some(text) = action.parameters.get("text")
            .and_then(|v| v.as_str()) {
            
            // Simular digitação caractere por caractere
            for ch in text.chars() {
                // TODO: Implementar mapeamento de caracteres para teclas
                // Por enquanto, usar uma abordagem simplificada
                sleep(Duration::from_millis(10)).await;
            }
        }

        Ok(())
    }

    async fn execute_system_command(&self, action: &Action) -> Result<(), Box<dyn std::error::Error>> {
        if let Some(command) = action.parameters.get("command")
            .and_then(|v| v.as_str()) {
            
            #[cfg(target_os = "windows")]
            {
                use std::process::Command;
                Command::new("cmd")
                    .args(["/C", command])
                    .spawn()?;
            }
            
            #[cfg(target_os = "macos")]
            {
                use std::process::Command;
                Command::new("sh")
                    .args(["-c", command])
                    .spawn()?;
            }
            
            #[cfg(target_os = "linux")]
            {
                use std::process::Command;
                Command::new("sh")
                    .args(["-c", command])
                    .spawn()?;
            }
        }

        Ok(())
    }

    async fn execute_delay(&self, action: &Action) -> Result<(), Box<dyn std::error::Error>> {
        if let Some(ms) = action.parameters.get("milliseconds")
            .and_then(|v| v.as_u64()) {
            sleep(Duration::from_millis(ms)).await;
        }

        Ok(())
    }

    fn parse_key(&self, key_str: &str) -> Result<Key, Box<dyn std::error::Error>> {
        // Mapear strings para teclas do rdev
        // Implementação simplificada - expandir conforme necessário
        match key_str.to_uppercase().as_str() {
            "CTRL" | "CONTROL" => Ok(Key::ControlLeft),
            "SHIFT" => Ok(Key::ShiftLeft),
            "ALT" => Ok(Key::AltLeft),
            "META" | "CMD" | "WIN" => Ok(Key::MetaLeft),
            "ENTER" => Ok(Key::Return),
            "SPACE" => Ok(Key::Space),
            "TAB" => Ok(Key::Tab),
            "ESC" | "ESCAPE" => Ok(Key::Escape),
            "BACKSPACE" => Ok(Key::Backspace),
            "DELETE" => Ok(Key::Delete),
            "UP" => Ok(Key::UpArrow),
            "DOWN" => Ok(Key::DownArrow),
            "LEFT" => Ok(Key::LeftArrow),
            "RIGHT" => Ok(Key::RightArrow),
            _ => {
                // Tentar mapear para tecla de caractere
                if key_str.len() == 1 {
                    let ch = key_str.chars().next().unwrap();
                    // TODO: Implementar mapeamento completo de caracteres
                    Err(format!("Tecla não suportada: {}", key_str).into())
                } else {
                    Err(format!("Tecla não reconhecida: {}", key_str).into())
                }
            }
        }
    }

    fn get_current_profile(&self) -> Result<&Profile, Box<dyn std::error::Error>> {
        if let Some(profile_id) = &self.current_profile_id {
            self.profiles.get(profile_id)
                .ok_or_else(|| "Perfil não encontrado".into())
        } else if let Some((_, profile)) = self.profiles.iter().next() {
            Ok(profile)
        } else {
            Err("Nenhum perfil disponível".into())
        }
    }
}

