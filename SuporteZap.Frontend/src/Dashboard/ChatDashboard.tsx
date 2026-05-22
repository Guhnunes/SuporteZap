import React, { useState, useEffect } from 'react';
import axios from 'axios';
import Sidebar from './Sidebar';
import '../assets/css/Dashboard/ChatDashboard.css';

const API_URL = 'http://localhost:5000/api/whatsapp';

export default function ChatDashboard() {
  const [selectedChatId, setSelectedChatId] = useState<string | null>(null);
  const [messages, setMessages] = useState<any[]>([]);
  const [loadingMessages, setLoadingMessages] = useState(false);
  
  // Estados para gerenciar as conversas da Sidebar
  const [chats, setChats] = useState<any[]>([]);
  const [loadingChats, setLoadingChats] = useState(false);

  // Armazena o texto que o usuário digita na barra inferior
  const [typedMessage, setTypedMessage] = useState("");

  // 🔄 1. Carrega a lista de conversas assim que o componente entra na tela (Tratamento Oficial v2)
  // 🔄 1. Carrega a lista de conversas assim que o componente entra na tela (Tratamento Oficial v2)
  useEffect(() => {
    const fetchChats = async () => {
      setLoadingChats(true);
      console.log("🚀 Iniciando busca de contatos via API C#...");
      try {
        const response = await axios.get(`${API_URL}/chats`);
        console.log("📦 Dados brutos dos CHATS recebidos do C#:", response.data);

        let chatsData = response.data;
        if (typeof chatsData === 'string') {
          try { chatsData = JSON.parse(chatsData); } catch(e) {}
        }

        // 🔥 ESCAVAÇÃO OFICIAL DA V2:
        // A Evolution v2 joga o array de conversas dentro de response.records
        let finalArray = [];
        
        if (chatsData && chatsData.response && Array.isArray(chatsData.response.records)) {
          finalArray = chatsData.response.records; // 👈 Padrão exato da doc v2/find-chats
        } else if (chatsData && chatsData.response && Array.isArray(chatsData.response.contacts)) {
          finalArray = chatsData.response.contacts; 
        } else if (chatsData && Array.isArray(chatsData.records)) {
          finalArray = chatsData.records;
        } else if (chatsData && Array.isArray(chatsData.data)) {
          finalArray = chatsData.data;
        } else if (Array.isArray(chatsData)) {
          finalArray = chatsData;
        }

        console.log("📐 Array extraído e pronto para uso na Sidebar:", finalArray);
        setChats(finalArray);
      } catch (error: any) {
        console.error("❌ Erro ao processar requisição de chats:", error.message);
      } finally {
        setLoadingChats(false);
      }
    };

    fetchChats();
  }, []);

  // 🔄 2. Carrega as mensagens do chat selecionado (Compatibilidade Total com v2.2.3)
  useEffect(() => {
    if (!selectedChatId) return;

    const fetchMessages = async () => {
      setLoadingMessages(true);
      try {
        console.log(`⏳ Buscando histórico de mensagens para: ${selectedChatId}`);
        const response = await axios.get(`${API_URL}/chats/${selectedChatId}/messages`);
        
        console.log("📦 Histórico BRUTO recebido do C#:", response.data);

        let chatsData = response.data;
        if (typeof chatsData === 'string') {
          try { chatsData = JSON.parse(chatsData); } catch(e) {}
        }

        // 🔥 ESCAVAÇÃO CIRÚRGICA V2.2.3:
        // A Evolution insere os balões em response.records ou na raiz de records.
        let finalMessages = [];
        
        if (chatsData && chatsData.response && Array.isArray(chatsData.response.records)) {
          finalMessages = chatsData.response.records; // Padrão v2.2.3 oficial
        } else if (chatsData && Array.isArray(chatsData.records)) {
          finalMessages = chatsData.records;
        } else if (chatsData && Array.isArray(chatsData.messages)) {
          finalMessages = chatsData.messages;
        } else if (Array.isArray(chatsData)) {
          finalMessages = chatsData;
        }

        console.log("📐 Lista final de mensagens tratada para o loop:", finalMessages);
        setMessages(finalMessages);
      } catch (error) {
        console.error("❌ Erro catastrófico ao carregar mensagens:", error);
        setMessages([]); // Proteção para não travar a tela
      } finally {
        setLoadingMessages(false);
      }
    };

    fetchMessages();
  }, [selectedChatId]);

  // 🔥 Dispara a mensagem para o C# e adiciona na lista visual localmente
  const handleSendMessage = async () => {
    if (!typedMessage.trim() || !selectedChatId) return;

    try {
      await axios.post(`${API_URL}/chats/send`, {
        toJid: selectedChatId,
        text: typedMessage
      });

      // Atualização Otimista: Garante que a estrutura local bata com a renderização profunda abaixo
      const novaMensagemLocal = {
        key: { fromMe: true },
        message: { conversation: typedMessage }
      };

      setMessages(prev => [...prev, novaMensagemLocal]);
      setTypedMessage(""); 
    } catch (error) {
      console.error("❌ Falha ao enviar mensagem:", error);
      alert("Não foi possível enviar a mensagem. Verifique se o Back-end C# está ativo.");
    }
  };

  return (
    <div className="dashboard-container">
      
      <Sidebar 
        activeChatId={selectedChatId} 
        onSelectChat={(id) => setSelectedChatId(id)} 
        chats={chats}
        loadingChats={loadingChats}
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
            <h1 className="dashboard-title">Bem-vindo ao <span>SuporteZap</span></h1>
            <p className="dashboard-subtitle">Imagine uma mensagem bonita aqui.</p>
            <div className="actions-row">
              <button className="download-windows-btn">Botão 1</button>
              <div className="beta-version-badge">Botão 2</div>
            </div>
            <span className="version-footer">Version 1.0.0</span>
          </>
        ) : (
          <div style={{ width: '100%', height: '100%', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', padding: '20px', boxSizing: 'border-box' }}>
            <div style={{ borderBottom: '1px solid #162620', paddingBottom: '15px', textAlign: 'left' }}>
              
              {/* 🔥 TITULO CABEÇALHO CORRIGIDO: Varredura total v2.2.3 para sumir com o pushName nulo */}
              <h2 style={{ margin: 0, color: '#fff', fontSize: '18px' }}>
                {(() => {
                  const conversaAtiva = chats.find(c => (c.id || c.remoteJid) === selectedChatId);
                  if (!conversaAtiva) return selectedChatId?.split('@')[0] || "Conversa";

                  const nomeIdentificado = 
                    conversaAtiva.name || 
                    conversaAtiva.pushName || 
                    conversaAtiva.verifiedName ||
                    conversaAtiva.profile?.name ||
                    conversaAtiva.contact?.name;

                  return nomeIdentificado || (typeof selectedChatId === 'string' ? selectedChatId.split('@')[0] : "Conversa");
                })()}
              </h2>
              
              <span style={{ color: '#10b981', fontSize: '13px' }}>● Conectado via Evolution API</span>
            </div>

            <div style={{ flex: 1, padding: '20px 0', overflowY: 'auto', display: 'flex', flexDirection: 'column', gap: '12px' }}>
              {loadingMessages ? (
                <p style={{ color: '#10b981', textAlign: 'center' }}>Buscando histórico no WhatsApp...</p>
              ) : messages.length === 0 ? (
                <p style={{ color: '#63806a', textAlign: 'center' }}>Nenhuma mensagem encontrada nesta conversa.</p>
              ) : (
                messages.map((msg: any, index: number) => {
                  // EXTRAÇÃO PROFUNDA V2: Varre todas as variações de chaves onde a Evolution guarda o texto da mensagem
                  const messageText = 
                    msg.message?.conversation || 
                    msg.message?.extendedTextMessage?.text || 
                    msg.message?.imageMessage?.caption || 
                    msg.message?.videoMessage?.caption ||
                    msg.messageContent || 
                    "Mídia ou mensagem não suportada";

                  // Identifica quem enviou a mensagem
                  const fromMe = msg.key?.fromMe;

                  return (
                    <div 
                      key={index} 
                      style={{ 
                        background: fromMe ? '#1c352b' : '#12221c', 
                        border: fromMe ? '1px solid #234739' : '1px solid #1c352b',
                        padding: '12px 16px', 
                        borderRadius: '12px', 
                        maxWidth: '65%', 
                        color: '#fff',
                        fontSize: '14px',
                        alignSelf: fromMe ? 'flex-end' : 'flex-start',
                        boxShadow: '0 2px 8px rgba(0,0,0,0.2)'
                      }}
                    >
                      {messageText}
                    </div>
                  );
                })
              )}
            </div>

            {/* INPUT E BOTÃO CONFIGURADOS COM TRATAMENTO DE ESTADO */}
            <div style={{ display: 'flex', gap: '10px', alignItems: 'center' }}>
              <input 
                type="text" 
                placeholder="Digite uma mensagem..." 
                value={typedMessage}
                onChange={(e) => setTypedMessage(e.target.value)}
                onKeyDown={(e) => { if (e.key === 'Enter') handleSendMessage(); }}
                style={{ flex: 1, backgroundColor: '#12221c', border: '1px solid #1c352b', borderRadius: '10px', padding: '15px', color: '#fff', outline: 'none', fontSize: '14px' }} 
              />
              <button 
                onClick={handleSendMessage}
                style={{ backgroundColor: '#10b981', color: '#050b08', border: 'none', borderRadius: '10px', padding: '15px 25px', fontWeight: 'bold', cursor: 'pointer', fontSize: '14px' }}
              >
                Enviar
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}