import React from 'react';
import '../assets/css/Dashboard/Sidebar.css';

// Definimos o que a Sidebar precisa receber agora
interface SidebarProps {
  activeChatId: string | null;
  onSelectChat: (id: string) => void;
  chats: any[]; // Lista de chats reais vinda da API
  loadingChats: boolean;
  onNewChat: (jid: string) => void; // 👈 Mapeado na Interface
}

export default function Sidebar({ activeChatId, onSelectChat, chats, loadingChats, onNewChat }: SidebarProps) {
  return (
    <div className="sidebar">
      <div className="sidebar-header">
        <h2>Conversas</h2>
        <span style={{ color: '#a3b899', cursor: 'pointer' }}>⋮</span>
      </div>

      <div className="search-box">
        <span style={{ color: '#63806a' }}>🔍</span>
        <input type="text" placeholder="Buscar conversas..." />
      </div>

      {/* Lista de Conversas Dinâmica */}
      <div className="chats-list" style={{ flex: 1, overflowY: 'auto' }}>
        {loadingChats ? (
          <p style={{ color: '#10b981', textAlign: 'center', fontSize: '14px' }}>Carregando contatos...</p>
        ) : chats.length === 0 ? (
          <p style={{ color: '#63806a', textAlign: 'center', fontSize: '14px' }}>Nenhuma conversa ativa.</p>
        ) : (
          chats.map((chat: any, index: number) => {
            // 1. Identifica o JID (ID único do WhatsApp)
            const jid = chat.id || chat.remoteJid || chat.jid || (chat.id && typeof chat.id === 'object' ? chat.id._serialized : null);
            
            // Segurança básica: se não houver identificador, pula o registro
            if (!jid) return null;

            // 2. 🔥 VARREDURA DE NOME COM SUPORTE A FALLBACK CONTRA NULL (@lid)
            let name = 
              chat.name || 
              chat.pushName || 
              chat.verifiedName ||
              chat.profile?.name ||        // Comum na v2 (objeto profile)
              chat.profile?.pushName || 
              chat.contact?.name ||        // Comum em rotas de mensagem
              chat.contact?.pushName;

            // Se o nome continuou nulo (como acontece com IDs técnicos de sincronização)
            if (!name) {
              // Corta o JID para pegar apenas o número puro antes do '@' (limpa @lid ou @s.whatsapp.net)
              name = typeof jid === 'string' ? jid.split('@')[0] : 'Contato';
            }
            
            // 3. Extração profunda para o preview da última mensagem
            const preview = 
              chat.msgContent || 
              chat.lastMessage?.message?.conversation || 
              chat.lastMessage?.message?.extendedTextMessage?.text || 
              "Histórico de conversa";

            return (
              <div 
                key={jid || index} 
                className={`chat-card ${activeChatId === jid ? 'active-chat' : ''}`}
                onClick={() => onSelectChat(jid)}
                style={{ display: 'flex', alignItems: 'center', gap: '12px', padding: '12px', borderRadius: '12px', cursor: 'pointer', marginBottom: '4px' }}
              >
                <div style={{
                  width: '44px', height: '44px', borderRadius: '50%', 
                  backgroundColor: '#1e3a8a',
                  display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '18px',
                  minWidth: '44px'
                }}>
                  👤
                </div>
                <div className="chat-info" style={{ flex: 1, textAlign: 'left' }}>
                  <div className="chat-info-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    {/* Renderiza o nome ou o número limpo sem erros */}
                    <span className="chat-name" style={{ color: '#fff', fontWeight: '600', fontSize: '14px' }}>{name}</span>
                  </div>
                  <div className="chat-preview" style={{ color: '#a3b899', fontSize: '13px', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis', maxWidth: '180px' }}>
                    {preview}
                  </div>
                </div>
              </div>
            );
          })
        )}
      </div>

      {/* Botão Inferior Nova Mensagem */}
      <button 
        className="new-message-btn"
        onClick={() => {
          const numero = prompt("Digite o número do WhatsApp com o DDD (Ex: 5511999999999):");
          if (numero) {
            // Formata no padrão exigido pelo WhatsApp e pela Evolution API
            const jidFormatado = numero.includes("@s.whatsapp.net") ? numero : `${numero}@s.whatsapp.net`;
            onNewChat(jidFormatado);
          }
        }}
      >
        <span>+</span> Nova conversa
      </button>
    </div>
  );
}