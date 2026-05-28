import React, { useState, useEffect, useRef } from 'react';
import '../assets/css/Dashboard/Sidebar.css';

interface SidebarProps {
  instanceName: string;
  activeChatId: string | null;
  onSelectChat: (id: string) => void;
  chats: any[]; 
  loadingChats: boolean;
  onNewChat: (jid: string) => void;
  onDisconnectInstance: () => void;
}

// 🔥 Definimos os tipos de filtros disponíveis
type ChatFilter = 'all' | 'conversas' | 'grupos';

export default function Sidebar({ instanceName, activeChatId, onSelectChat, chats, loadingChats, onNewChat, onDisconnectInstance }: SidebarProps) {
  const [dropdownOpen, setDropdownOpen] = useState(false);
  const dropdownRef = useRef<HTMLDivElement>(null);
  const [agentName, setAgentName] = useState('Agente');

  // 🔥 NOVO: Estado para controlar qual filtro está ativo (Padrão: 'all')
  const [activeFilter, setActiveFilter] = useState<ChatFilter>('all');

  useEffect(() => {
    const savedUser = localStorage.getItem('user');
    if (savedUser) {
      try {
        const userObj = JSON.parse(savedUser);
        const name = userObj.name || userObj.Name || 'Agente';
        setAgentName(name);
      } catch (e) {
        console.error("Erro ao ler o nome do agente do localStorage:", e);
      }
    }
  }, []);

  useEffect(() => {
    function handleClickOutside(event: MouseEvent) {
      if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
        setDropdownOpen(false);
      }
    }
    document.addEventListener("mousedown", handleClickOutside);
    return () => document.removeEventListener("mousedown", handleClickOutside);
  }, []);

  // Deduplicação blindada com Map
  const chatsUnicosMap = new Map();
  if (Array.isArray(chats)) {
    chats.forEach((chat, index) => {
      const id = chat.remoteJid || chat.id || chat.jid || `sem-id-${index}`;
      if (!chatsUnicosMap.has(id)) {
        chatsUnicosMap.set(id, chat);
      }
    });
  }
  
  const chatsCompletos = Array.from(chatsUnicosMap.values());

  // 🔥 NOVO: Lógica que filtra os chats em tempo real com base no botão clicado
  const chatsParaRenderizar = chatsCompletos.filter((chat) => {
    const id = chat.remoteJid || chat.id || chat.jid || '';
    
    // No ecossistema do WhatsApp/Evolution, grupos terminam com "@g.us"
    const isGroup = id.endsWith('@g.us') || chat.isGroup === true;

    if (activeFilter === 'conversas') return !isGroup; // Esconde grupos
    if (activeFilter === 'grupos') return isGroup;     // Esconde conversas individuais
    return true; // Filtro 'all' mostra tudo
  });

  return (
    <div className="sidebar" ref={dropdownRef}>
      {/* Cabeçalho da Sidebar */}
      <div className="sidebar-header">
        <div className="instance-info-container">
          <h2 className="instance-title">{agentName}</h2>
          <span className="instance-status-dot"> ● {instanceName || 'Instância'} - Conectado</span>
        </div>
        
        <span 
          className={`header-options ${dropdownOpen ? 'active' : ''}`}
          onClick={() => setDropdownOpen(!dropdownOpen)}
        >
          ⋮
        </span>

        {dropdownOpen && (
          <div className="dropdown-menu">
            <button 
              className="dropdown-item" 
              onClick={() => {
                setDropdownOpen(false);
                onDisconnectInstance();
              }}
            >
              🔄 Trocar Instância
            </button>
          </div>
        )}
      </div>

      {/* Caixa de Busca */}
      <div className="search-box">
        <span>🔍</span>
        <input type="text" placeholder="Buscar conversas..." />
      </div>

      {/* 🔥 NOVO: Div de Filtros em formato de pílula */}
      {/* <div> dos Filtros Corrigida e Blindada no Sidebar.tsx */}
<div className="sidebar-filters">
  <button 
    className={`filter-badge filter-all ${activeFilter === 'all' ? 'active' : ''}`}
    onClick={() => setActiveFilter('all')}
  >
    Tudo
  </button>
  <button 
    className={`filter-badge filter-conversas ${activeFilter === 'conversas' ? 'active' : ''}`}
    onClick={() => setActiveFilter('conversas')}
  >
    Conversas
  </button>
  <button 
    className={`filter-badge filter-grupos ${activeFilter === 'grupos' ? 'active' : ''}`}
    onClick={() => setActiveFilter('grupos')}
  >
    Grupos
  </button>
</div>

      {/* Lista de Conversas */}
      <div className="chats-list">
        {loadingChats ? (
          <p className="chats-feedback-text loading">Carregando contatos...</p>
        ) : chatsParaRenderizar.length === 0 ? (
          <p className="chats-feedback-text empty">
            {activeFilter === 'conversas' && "Nenhuma conversa individual ativa."}
            {activeFilter === 'grupos' && "Nenhum grupo ativo encontrado."}
            {activeFilter === 'all' && "Nenhuma conversa ativa."}
          </p>
        ) : (
          chatsParaRenderizar.map((chat: any, index: number) => {
            const jid = chat.remoteJid || chat.id || chat.jid;
            const idGarantido = jid || `contato-desconhecido-${index}`;
            const reactKey = `${idGarantido}-${index}`;
            const nomeIdentificado = chat.pushName || chat.name || chat.verifiedName;

            let displayName = "";
            if (
              nomeIdentificado && 
              typeof nomeIdentificado === 'string' && 
              nomeIdentificado.trim() !== "" && 
              nomeIdentificado.toLowerCase() !== "null"
            ) {
              displayName = nomeIdentificado; 
            } else {
              if (typeof idGarantido === 'string') {
                if (idGarantido.includes("@lid")) {
                   displayName = "Cliente Desconhecido"; 
                } else if (idGarantido.includes('@')) {
                   displayName = idGarantido.split('@')[0]; 
                } else {
                   displayName = idGarantido;
                }
              } else {
                displayName = idGarantido;
              }
            }
            
            const preview = 
              chat.msgContent || 
              chat.message?.conversation || 
              chat.lastMessage?.message?.conversation || 
              "Conversa ativa";

            return (
              <div 
                key={reactKey} 
                className={`chat-card ${activeChatId === idGarantido ? 'active-chat' : ''}`}
                onClick={() => onSelectChat(idGarantido)}
              >
                {/* Ícone customizado automático se for Grupo */}
                <div 
                  className="avatar-fallback"
                  style={{ display: chat.profilePicUrl ? 'none' : 'flex' }}
                >
                  {(idGarantido.endsWith('@g.us') || chat.isGroup) ? '👥' : '👤'}
                </div>

                <div className="chat-info">
                  <div className="chat-info-header">
                    <span className="chat-name">{displayName}</span>
                  </div>
                  <div className="chat-preview">{preview}</div>
                </div>
              </div>
            );
          })
        )}
      </div>

      <button 
        className="new-message-btn"
        onClick={() => {
          const numero = prompt("Digite o número do WhatsApp com o DDD (Ex: 5511999999999):");
          if (numero) {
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