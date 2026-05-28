import React from 'react';
import { BrowserRouter, Routes, Route, Navigate, Outlet } from 'react-router-dom';
import InstancesList from './Dashboard/InstancesList'; 
import InstancesManager from './Dashboard/InstancesManager'; 
import ChatDashboard from './Dashboard/ChatDashboard';
import Login from './Login/Login';

// 🔥 Função simples de checagem (não é um componente, é apenas uma função comum)
const isAuthenticated = () => !!localStorage.getItem('user');

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        {/* Rota Pública */}
        <Route path="/login" element={<Login />} />

        {/* 🛡️ GRUPO DE ROTAS PROTEGIDAS CORRIGIDO */}
        {/* Passamos a condicional diretamente no elemento usando o <Outlet /> nativo */}
        <Route 
          element={isAuthenticated() ? <Outlet /> : <Navigate to="/login" replace />}
        >
          {/* Rota do seu painel de chat */}
          <Route path="/" element={<ChatDashboard />} />

          {/* Rota da sua tabela de listagem */}
          <Route path="/instances" element={<InstancesList />} />
          
          {/* Rota para a tela do QR Code */}
          <Route path="/create" element={<InstancesManager />} />
        </Route>

        {/* Fallback de segurança */}
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  );
}