import React, { useState, useEffect } from 'react';
import axios from 'axios';
import Sidebar from './Sidebar';
import InstanceSelector from './InstanceSelector'; 
import '../assets/css/Dashboard/ChatDashboard.css';
import { BACKEND_URL } from '../config';
import { HubConnectionBuilder, HubConnection } from '@microsoft/signalr';

export default function ChatDashboard() {
  const [selectedInstance, setSelectedInstance] = useState<string | null>(() => {
    const savedUser = localStorage.getItem('user');
    if (savedUser) {
      try {
        const userObj = JSON.parse(savedUser);
        return userObj.lastSelectedInstance || userObj.LastSelectedInstance || userObj.last_selected_instance || null;
      } catch (e) {
        console.error("Erro ao ler JSON do usuário no init:", e);
      }
    }
    return null;
  });

  const [selectedChatId, setSelectedChatId] = useState<string | null>(null);
  const [messages, setMessages] = useState<any[]>([]);
  const [loadingMessages, setLoadingMessages] = useState(false);
  const [chats, setChats] = useState<any[]>([]);
  const [loadingChats, setLoadingChats] = useState(false);
  const [typedMessage, setTypedMessage] = useState("");
  const [isSending, setIsSending] = useState(false);
  const [connection, setConnection] = useState<HubConnection | null>(null);

  const handlePersistInstance = async (instanceName: string) => {
    const savedUser = localStorage.getItem('user');
    if (!savedUser) return;
    try {
      const userObj = JSON.parse(savedUser);
      const userId = userObj.id || userObj.Id;
      if (!userId) {
        setSelectedInstance(instanceName);
        return;
      }
      // 🟢 CORRIGIDO: Adicionado /api explicitamente para bater em /api/users/update-instance
      await axios.post(`${BACKEND_URL}/api/users/update-instance`, { userId, instanceName });
      userObj.lastSelectedInstance = instanceName;
      localStorage.setItem('user', JSON.stringify(userObj));
      setSelectedInstance(instanceName);
    } catch (error: any) {
      setSelectedInstance(instanceName);
    }
  };

  // 🔄 1. Carrega a lista de conversas da Sidebar (SQLite C#)
  useEffect(() => {
    if (!selectedInstance) return;

    const fetchChats = async () => {
      setLoadingChats(true);
      setChats([]); 
      try {
        // 🟢 CORRIGIDO: Adicionado /api explicitamente para bater em /api/chats
        const response = await axios.get(`${BACKEND_URL}/api/chats`, {
          headers: { 'instance': selectedInstance } 
        });
        setChats(Array.isArray(response.data) ? response.data : []);
      } catch (error: any) {
        console.error("❌ Erro ao buscar chats locais:", error.message);
      } finally {
        setLoadingChats(false);
      }
    };

    fetchChats();
  }, [selectedInstance]);

  // 🔌 2. INICIALIZAÇÃO DO WEBSOCKET
  useEffect(() => {
    // 🟢 MANTIDO: O SignalR mapeia direto na raiz (/chatHub), então não precisa de /api aqui!
    const newConnection = new HubConnectionBuilder()
      .withUrl(`${BACKEND_URL}/chatHub`)
      .withAutomaticReconnect()
      .build();

    setConnection(newConnection);

    return () => {
      if (newConnection) {
        newConnection.stop();
      }
    };
  }, []);

  // 🔄 3. CARREGA O HISTÓRICO DE MENSAGENS
  useEffect(() => {
    if (!selectedChatId || !selectedInstance) return;

    const fetchMessages = async () => {
      setLoadingMessages(true);
      try {
        console.log(`⏳ Solicitando histórico ao C# para: ${selectedChatId}`);
        // 🟢 CORRIGIDO: Adicionado /api explicitamente para bater em /api/chats/{id}/messages
        const response = await axios.get(`${BACKEND_URL}/api/chats/${encodeURIComponent(selectedChatId)}/messages`, {
          headers: { 'instance': selectedInstance } 
        });
        setMessages(Array.isArray(response.data) ? response.data : []);
      } catch (error) {
        console.error("❌ Erro ao carregar mensagens do banco local:", error);
        setMessages([]); 
      } finally {
        setLoadingMessages(false);
      }
    };

    fetchMessages();
  }, [selectedChatId, selectedInstance]);

  // 📡 4. ESCUTA WEBHOOKS VIA SIGNALR
  useEffect(() => {
    if (!connection || !selectedInstance) return;

    if (connection.state === "Disconnected") {
      connection.start()
        .then(() => console.log('⚡ Conectado ao SignalR do C# com sucesso!'))
        .catch(error => console.error('❌ Erro ao conectar ao SignalR:', error));
    }

    connection.on('ReceiveMessage', (data) => {
      if (data.instanceName.toLowerCase() !== selectedInstance.toLowerCase()) return;

      console.log("🔔 Evento em tempo real capturado:", data);

      if (selectedChatId === data.chatId) {
        setMessages((prevMessages) => {
          const filtradas = prevMessages.filter(m => m.id !== data.message.id && !m.id.startsWith("LOC-"));
          return [...filtradas, data.message];
        });
      }

      setChats((prevChats) => {
        const filtrados = prevChats.filter(c => (c.id || c.remoteJid) !== data.chatId);
        return [data.chatUpdate, ...filtrados];
      });
    });

    return () => {
      connection.off('ReceiveMessage');
    };
  }, [connection, selectedInstance, selectedChatId]);

  // 🔥 5. Enviar mensagem para o C#
  const handleSendMessage = async () => {
    if (!typedMessage.trim() || !selectedChatId || !selectedInstance || isSending) return;

    const textToSend = typedMessage;
    setTypedMessage(""); 
    setIsSending(true);   

    try {
      let cleanJid = selectedChatId;
      if (cleanJid.endsWith("@lid")) {
        cleanJid = `${cleanJid.split("@")[0]}@s.whatsapp.net`;
      }

      // 🟢 CORRIGIDO: Adicionado /api para bater certinho no endpoint /api/chats/send do C#
      await axios.post(`${BACKEND_URL}/api/chats/send`, {
        toJid: cleanJid,
        text: textToSend
      }, {
        headers: { 
          "instance": selectedInstance,
          "Content-Type": "application/json"
        }
      });

      console.log("🚀 Disparo processado!");

    } catch (error) {
      console.error("❌ Erro no fluxo de envio:", error);
      setTypedMessage(textToSend); 
    } finally {
      setIsSending(false);
    }
  };

  if (!selectedInstance) {
    return <InstanceSelector onSelectInstance={(name) => handlePersistInstance(name)} />;
  }

  return (
    <div className="dashboard-container">
      <Sidebar 
        instanceName={selectedInstance}
        activeChatId={selectedChatId} 
        onSelectChat={(id) => setSelectedChatId(id)} 
        chats={chats}
        loadingChats={loadingChats}
        onDisconnectInstance={() => {
          setSelectedInstance(null);
          setSelectedChatId(null); 
        }}
        onNewChat={(novoJid) => {
          const novoContatoSimulado = {
            remoteJid: novoJid,
            id: novoJid,
            name: novoJid.split('@')[0], 
            msgContent: "Nova conversa iniciada"
          };
          setChats(prevChats => [novoContatoSimulado, ...prevChats]);
          setSelectedChatId(novoJid);
        }}
      />

      <div className="main-chat-area">
        {selectedChatId === null ? (
          <>
            <div className="mock-chat-window">
              <div className="mock-bubble left"></div>
              <div className="mock-bubble left" style={{ width: '50%' }}></div>
              <div className="mock-bubble right" style={{ width: '60%' }}></div>
              <div className="floating-icon-badge">💬</div>
            </div>
            <h1 className="dashboard-title">Instância Ativa: <span>{selectedInstance}</span></h1>
            <p className="dashboard-subtitle">Selecione uma conversa ao lado para iniciar os atendimentos.</p>
          </>
        ) : (
          <div className="chat-window-wrapper">
            
            <div className="chat-window-header">
              <div>
                <h2>
                  {(() => {
                    const conversaAtiva = chats.find(c => (c.id || c.remoteJid) === selectedChatId);
                    if (!conversaAtiva) return selectedChatId?.split('@')[0] || "Conversa";
                    return conversaAtiva.name || selectedChatId.split('@')[0];
                  })()}
                </h2>
                <span>● Conectado via {selectedInstance}</span>
              </div>
            </div>

            <div className="chat-history">
              {loadingMessages ? (
                <p className="chat-feedback-text loading">Buscando histórico...</p>
              ) : messages.length === 0 ? (
                <p className="chat-feedback-text empty">Nenhuma mensagem encontrada nesta conversa.</p>
              ) : (
                messages.map((msg: any, index: number) => {
                  const messageText = msg.content || "Mensagem vazia";
                  const fromMe = msg.fromMe;

                  return (
                    <div 
                      key={msg.id || index} 
                      className={`message-bubble ${fromMe ? 'from-me' : 'from-client'}`}
                    >
                      {messageText}
                    </div>
                  );
                })
              )}
            </div>

            <div className="chat-input-area">
              <input 
                type="text" 
                placeholder="Digite uma mensagem..." 
                value={typedMessage}
                onChange={(e) => setTypedMessage(e.target.value)}
                onKeyDown={(e) => { if (e.key === 'Enter') handleSendMessage(); }}
              />
              <button onClick={handleSendMessage} className="btn-send" disabled={isSending}>
                {isSending ? "..." : "Enviar"}
              </button>
            </div>

          </div>
        )}
      </div>
    </div>
  );
}