import React, { useState, useEffect } from 'react';
import axios from 'axios';
import { BACKEND_URL } from '../config';
import { useNavigate } from 'react-router-dom'; // 👈 Importando o hook de navegação
import '../assets/css/Dashboard/InstanceSelector.css';

interface InstanceData {
  id: string;
  name: string;
  connected: boolean;
}

interface InstanceSelectorProps {
  onSelectInstance: (name: string) => void;
}

export default function InstanceSelector({ onSelectInstance }: InstanceSelectorProps) {
  const navigate = useNavigate(); 
  const [instances, setInstances] = useState<InstanceData[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    fetchInstances();
  }, []);

  const fetchInstances = async () => {
    setLoading(true);
    setError('');
    try {
      const response = await axios.get(`${BACKEND_URL}/whatsapp/instances`);
      const list = response.data?.data || response.data || [];
      setInstances(list);
    } catch (err) {
      console.error(err);
      setError('Erro ao carregar instâncias do servidor.');
    } finally {
      setLoading(false);
    }
  };

  // 🚪 Função para deslogar o usuário caso ele queira sair dessa tela
  const handleLogout = () => {
    localStorage.removeItem('user');
    localStorage.removeItem('token');
    navigate('/login');
  };

  return (
    <div className="selector-container">
      <div className="selector-card">
        
        {/* Cabeçalho */}
        <h2>Selecione uma Instância</h2>
        <p className="selector-subtitle">Escolha qual conexão do WhatsApp você deseja gerenciar agora</p>

        {error && <p className="error-box">{error}</p>}

        {loading ? (
          <p className="loading-text">Buscando instâncias ativas...</p>
        ) : instances.length === 0 ? (
          /* ⚙️ Cenário Tratado: Banco zerado / Nenhuma instância criada */
          <div className="empty-box" style={{ padding: '20px 0' }}>
            <p style={{ marginBottom: '20px', color: '#a3b899' }}>
              Nenhuma instância encontrada no sistema.
            </p>
            <button 
              className="btn-select-instance"
              onClick={() => navigate('/instances')}
              style={{ width: 'auto', padding: '12px 24px' }}
            >
              ⚙️ Criar Nova Instância
            </button>
          </div>
        ) : (
          /* Grid com as Instâncias vindas do C# */
          <div className="instances-grid">
            {instances.map((inst) => (
              <div key={inst.id} className="instance-item-card">
                <div className="instance-item-info">
                  <span className="instance-item-name">{inst.name}</span>
                  <span className={`status-pill ${inst.connected ? 'connected' : 'disconnected'}`}>
                    {inst.connected ? '● Conectado' : '○ Desconectado'}
                  </span>
                </div>
                
                <button 
                  className="btn-select-instance"
                  onClick={() => onSelectInstance(inst.name)}
                >
                  {inst.connected ? 'Ir às conversas 🚀' : 'Requer Conexão ⚠️'}
                </button>
              </div>
            ))}
          </div>
        )}

        {/* Rodapé sutil com opção de logout */}
        <div style={{ marginTop: '25px', borderTop: '1px solid #1c352b', paddingTop: '15px' }}>
          <button 
            onClick={handleLogout}
            style={{ background: 'transparent', border: 'none', color: '#ef4444', cursor: 'pointer', fontWeight: 'bold', fontSize: '13px' }}
          >
            Sair da Conta
          </button>
        </div>

      </div>
    </div>
  );
}