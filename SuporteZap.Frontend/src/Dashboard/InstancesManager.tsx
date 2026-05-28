import React, { useState, useEffect } from 'react';
import axios from 'axios';
import { useNavigate } from 'react-router-dom';
import { BACKEND_URL } from '../config'; 
import '../assets/css/Dashboard/InstancesManager.css';

export default function InstancesManager() {
  const navigate = useNavigate();

  const [instanceName, setInstanceName] = useState('');
  const [qrcodeUrl, setQrcodeUrl] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [statusMessage, setStatusMessage] = useState('');

  // =========================================================
  // Polling para verificar se o WhatsApp realizou a conexão
  // =========================================================
  useEffect(() => {
    let interval: ReturnType<typeof setInterval>;

    if (qrcodeUrl && instanceName) {
      interval = setInterval(async () => {
        try {
          const res = await axios.get(`${BACKEND_URL}/whatsapp/instances/${instanceName}/status`);
          const isConnected = res.data?.data?.connected || res.data?.instance?.connected || false;

          if (isConnected) {
            clearInterval(interval);
            setQrcodeUrl(null);
            setStatusMessage('✅ Aparelho conectado com sucesso! Redirecionando...');
            
            setTimeout(() => {
              navigate('/instances'); 
            }, 2000);
          }
        } catch (err) {
          console.log('⏳ Aguardando leitura do QR Code...');
        }
      }, 3000);
    }

    return () => {
      if (interval) clearInterval(interval);
    };
  }, [qrcodeUrl, instanceName, navigate]);

  // =========================================================
  // Função para criar a instância no C# e buscar o QR Code
  // =========================================================
  const handleCreateAndConnect = async () => {
    if (!instanceName.trim()) {
      setStatusMessage('⚠️ Por favor, digite um nome para a instância.');
      return;
    }

    setLoading(true);
    setQrcodeUrl(null);
    setStatusMessage('Enviando solicitação de criação ao servidor C#...');

    const config = {
      headers: {
        'Content-Type': 'application/json'
      }
    };

    try {
      setStatusMessage('Criando ou verificando instância no ecossistema...');
      const response = await axios.post(`${BACKEND_URL}/whatsapp/instances`, { 
        instanceName: instanceName 
      }, config);

      setStatusMessage('Processando resposta do servidor...');
      const qrData = response.data?.data?.Qrcode || response.data?.qrcode;

      if (qrData) {
        setQrcodeUrl(qrData);
        setStatusMessage('🚀 Sucesso! Escaneie o QR Code com o aplicativo do seu WhatsApp.');
      } else {
        setStatusMessage('ℹ️ Instância já está ativa ou não foi necessário gerar um novo QR Code.');
      }

    } catch (error: any) {
      console.error('❌ Falha na ponte React -> C# -> Evolution:', error);
      const errorDetail = error.response?.data?.detail || 'Verifique se o backend em C# está rodando.';
      setStatusMessage(`❌ Erro no Servidor: ${errorDetail}`);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="manager-container">
      <div className="manager-card">
        
        <h2>Evolution GO</h2>
        <p className="subtitle">Gerenciador de Instâncias via Backend C#</p>

        <div className="input-group">
          <label>NOME DA INSTÂNCIA:</label>
          <input 
            type="text" 
            value={instanceName}
            onChange={(e) => setInstanceName(e.target.value)}
            placeholder="Ex: gustavo"
          />
        </div>

        <button 
          onClick={handleCreateAndConnect}
          disabled={loading}
          className="btn-submit"
        >
          {loading ? '🔄 Processando no Servidor...' : '🔗 Gerar QR Code via Backend'}
        </button>

        {statusMessage && (
          <p className="status-box">
            {statusMessage}
          </p>
        )}

        {qrcodeUrl && (
          <div className="qrcode-box">
            <img src={qrcodeUrl} alt="WhatsApp QR Code" />
          </div>
        )}

      </div>
    </div>
  );
}