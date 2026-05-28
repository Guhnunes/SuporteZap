import React, { useState, useEffect } from 'react';
import axios from 'axios';
import { useNavigate } from 'react-router-dom';
import { BACKEND_URL } from '../config'; 
import '../assets/css/Dashboard/InstancesList.css';

interface InstanceData {
  id: string;
  name: string;
  connected: boolean;
  createdAt: string;
}

export default function InstancesList() {
  const navigate = useNavigate();

  const [instances, setInstances] = useState<InstanceData[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState('');

  useEffect(() => {
    fetchInstances();
  }, []);

  const fetchInstances = async () => {
    setLoading(true);
    setErrorMessage('');
    try {
      const response = await axios.get(`${BACKEND_URL}/whatsapp/instances`);
      const list = response.data?.data || response.data || [];
      setInstances(list);
    } catch (error) {
      console.error('Erro ao buscar instâncias:', error);
      setErrorMessage('Não foi possível carregar a lista de instâncias.');
    } finally {
      setLoading(false);
    }
  };

  const handleDeleteInstance = async (name: string) => {
    if (!window.confirm(`⚠️ Tem certeza que deseja excluir permanentemente a instância "${name}"?`)) {
      return;
    }

    try {
      setErrorMessage('');
      await axios.delete(`${BACKEND_URL}/whatsapp/instances/${name}`);
      setInstances(prev => prev.filter(inst => inst.name !== name));
    } catch (error) {
      console.error('Erro ao excluir instância:', error);
      setErrorMessage(`Falha ao excluir a instância "${name}".`);
    }
  };

  return (
    <div className="instances-container">
      <div className="instances-wrapper">
        
        {/* Cabeçalho */}
        <div className="instances-header">
          <div>
            <h2>Instâncias Ativas</h2>
            <p>Gerencie suas conexões</p>
          </div>
          
          <div className="button-group">
            {/* ⬅️ NOVO BOTÃO: Voltar ao Dashboard */}
            <button className="btn-back" onClick={() => navigate('/')}>
              ⬅️ Voltar
            </button>

            <button className="btn-create" onClick={() => navigate('/create')}>
              ➕ Criar Instância
            </button>

            <button className="btn-refresh" onClick={fetchInstances}>
              🔄 Atualizar
            </button>
          </div>
        </div>

        {errorMessage && (
          <p className="error-box">
            {errorMessage}
          </p>
        )}

        {loading ? (
          <p className="loading-text">Carregando instâncias do servidor C#...</p>
        ) : instances.length === 0 ? (
          <div className="empty-box">
            <p>Nenhuma instância encontrada no sistema.</p>
          </div>
        ) : (
          <div className="table-container">
            <table className="instances-table">
              <thead>
                <tr>
                  <th>NOME</th>
                  <th>ID DA INSTÂNCIA (UUID)</th>
                  <th>STATUS</th>
                  <th style={{ textAlign: 'center' }}>AÇÕES</th>
                </tr>
              </thead>
              <tbody>
                {instances.map((inst) => (
                  <tr key={inst.id}>
                    <td className="instance-name">{inst.name}</td>
                    <td className="instance-uuid">{inst.id}</td>
                    <td>
                      <span className={`status-badge ${inst.connected ? 'connected' : 'disconnected'}`}>
                        {inst.connected ? '● Conectado' : '○ Desconectado'}
                      </span>
                    </td>
                    <td>
                      <button className="btn-delete" onClick={() => handleDeleteInstance(inst.name)}>
                        Excluir
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

      </div>
    </div>
  );
}