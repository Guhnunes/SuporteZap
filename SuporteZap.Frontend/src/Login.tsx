// Login.tsx
import React, { useState } from 'react';
import axios from 'axios';
import './assets/css/Login.css'; // 👈 Importação mágica do CSS!

const API_URL = 'http://localhost:5000/api/auth';

export default function Login() {
  const [activeTab, setActiveTab] = useState<'login' | 'register'>('login');
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [message, setMessage] = useState<{ text: string; isError: boolean } | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setMessage(null);

    try {
      if (activeTab === 'login') {
        const response = await axios.post(`${API_URL}/login`, { email, password });
        setMessage({ text: response.data.message, isError: false });
        console.log('Usuário autenticado:', response.data.user);
      } else {
        const response = await axios.post(`${API_URL}/register`, { name, email, password });
        setMessage({ text: response.data.message, isError: false });
        setName('');
        setActiveTab('login');
      }
    } catch (error: any) {
      const errorMessage = error.response?.data?.message || 'Erro na comunicação.';
      setMessage({ text: errorMessage, isError: true });
    }
  };

  return (
    <div className="login-container">
      <div className="login-card">
        
        {/* Abas */}
        <div className="tab-container">
          <button 
            type="button"
            onClick={() => { setActiveTab('login'); setMessage(null); }}
            className={`tab-button ${activeTab === 'login' ? 'active' : ''}`}
          >
            Login
          </button>
          <button 
            type="button"
            onClick={() => { setActiveTab('register'); setMessage(null); }}
            className={`tab-button ${activeTab === 'register' ? 'active' : ''}`}
          >
            Registre-se
          </button>
        </div>

        {/* Feedback de erro ou sucesso */}
        {message && (
          <div className={`alert-message ${message.isError ? 'alert-error' : 'alert-success'}`}>
            {message.text}
          </div>
        )}

        {/* Formulário */}
        <form onSubmit={handleSubmit} className="login-form">
          
          {activeTab === 'register' && (
            <div className="input-group">
              <label className="input-label">Nome</label>
              <input 
                type="text" 
                placeholder="Gustavo Henrique"
                value={name}
                onChange={(e) => setName(e.target.value)}
                className="form-input"
                required
              />
            </div>
          )}

          <div className="input-group">
            <label className="input-label">E-mail</label>
            <input 
              type="email" 
              placeholder="teste@gmail.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="form-input"
              required
            />
          </div>

          <div className="input-group">
            <label className="input-label">Senha</label>
            <input 
              type="password" 
              placeholder="••••••••"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              className="form-input"
              required
            />
          </div>

          {activeTab === 'login' && (
            <div className="forgot-password-container">
              <a href="#forgot" className="forgot-password-link">Esqueceu a senha?</a>
            </div>
          )}

          <button type="submit" className="submit-button">
            {activeTab === 'login' ? 'Logar' : 'Registrar'} →
          </button>
        </form>
      </div>
    </div>
  );
}