import React, { useState } from 'react';

export default function Login() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    console.log('Dados de login:', { email, password });
    // Aqui depois faremos a ponte com o C#
  };

  return (
    <div style={styles.container}>
      <div style={styles.card}>
        
        {/* Alternador Log In / Sign Up */}
        <div style={styles.tabContainer}>
          <button style={{ ...styles.tabButton, ...styles.activeTab }}>Login</button>
          <button style={styles.tabButton}>Registre-se</button>
        </div>

        {/* Botões de Redes Sociais */}
        <div style={styles.socialContainer}>
          <button style={styles.socialButton}>
            <span style={styles.socialIcon}>🌐</span> Google
          </button>
          <button style={styles.socialButton}>
            <span style={styles.socialIcon}>🍏</span> Apple
          </button>
        </div>

        {/* Divisor "OR CONTINUE WITH" */}
        <div style={styles.dividerContainer}>
          <div style={styles.dividerLine}></div>
          <span style={styles.dividerText}>OU CONTINUE COM</span>
          <div style={styles.dividerLine}></div>
        </div>

        {/* Formulário */}
        <form onSubmit={handleSubmit} style={styles.form}>
          <div style={styles.inputGroup}>
            <label style={styles.label}>E-mail</label>
            <input 
              type="email" 
              placeholder="test@gmail.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              style={styles.input}
              required
            />
          </div>

          <div style={styles.inputGroup}>
            <label style={styles.label}>Senha</label>
            <input 
              type="password" 
              placeholder="••••••••"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              style={styles.input}
              required
            />
          </div>

          {/* Esqueci a senha */}
          <div style={styles.forgotPasswordContainer}>
            <a href="#forgot" style={styles.forgotPassword}>Esqueceu a senha?</a>
          </div>

          {/* Botão de Envio */}
          <button type="submit" style={styles.submitButton}>
            Entrar <span style={{ marginLeft: '8px' }}>→</span>
          </button>
        </form>
      </div>
    </div>
  );
}

// Estilização idêntica ao seu modelo (Paleta Dark Green & Neon Green)
const styles: { [key: string]: React.CSSProperties } = {
  container: {
    display: 'flex',
    justifyContent: 'center',
    alignItems: 'center',
    minHeight: '100vh',
    backgroundColor: '#0a1912', // Fundo verde escuro profundo do modelo
    fontFamily: "'Inter', sans-serif",
    padding: '20px',
  },
  card: {
    width: '100%',
    maxWidth: '400px',
    backgroundColor: '#11251c', // Card levemente mais claro
    padding: '40px 30px',
    borderRadius: '16px',
    boxShadow: '0 8px 32px rgba(0, 0, 0, 0.4)',
    textAlign: 'center',
  },
  tabContainer: {
    display: 'flex',
    backgroundColor: '#0a1912',
    padding: '6px',
    borderRadius: '30px',
    marginBottom: '30px',
  },
  tabButton: {
    flex: 1,
    padding: '12px',
    border: 'none',
    borderRadius: '25px',
    backgroundColor: 'transparent',
    color: '#a3b899',
    fontWeight: '600',
    cursor: 'pointer',
    fontSize: '15px',
    transition: 'all 0.2s ease',
  },
  activeTab: {
    backgroundColor: '#10b981', // Verde neon do botão ativo
    color: '#050b08',
  },
  socialContainer: {
    display: 'flex',
    gap: '15px',
    marginBottom: '30px',
  },
  socialButton: {
    flex: 1,
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    padding: '14px',
    borderRadius: '30px',
    border: '1px solid #1f3e30',
    backgroundColor: 'transparent',
    color: '#ffffff',
    fontWeight: '500',
    cursor: 'pointer',
    fontSize: '15px',
    transition: 'background-color 0.2s',
  },
  socialIcon: {
    marginRight: '8px',
    fontSize: '16px',
  },
  dividerContainer: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: '25px',
  },
  dividerLine: {
    flex: 1,
    height: '1px',
    backgroundColor: '#1f3e30',
  },
  dividerText: {
    padding: '0 15px',
    color: '#63806a',
    fontSize: '12px',
    fontWeight: '700',
    letterSpacing: '1px',
  },
  form: {
    textAlign: 'left',
  },
  inputGroup: {
    marginBottom: '20px',
  },
  label: {
    display: 'block',
    color: '#a3b899',
    fontSize: '14px',
    fontWeight: '500',
    marginBottom: '8px',
  },
  input: {
    width: '100%',
    padding: '16px',
    borderRadius: '12px',
    border: '1px solid #1f3e30',
    backgroundColor: '#0a1912',
    color: '#ffffff',
    fontSize: '15px',
    boxSizing: 'border-box',
    outline: 'none',
  },
  forgotPasswordContainer: {
    textAlign: 'right',
    marginBottom: '30px',
  },
  forgotPassword: {
    color: '#10b981',
    fontSize: '14px',
    fontWeight: '600',
    textDecoration: 'none',
  },
  submitButton: {
    width: '100%',
    padding: '16px',
    borderRadius: '30px',
    border: 'none',
    backgroundColor: '#10b981',
    color: '#050b08',
    fontSize: '16px',
    fontWeight: '700',
    cursor: 'pointer',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    boxShadow: '0 4px 12px rgba(16, 185, 129, 0.2)',
    transition: 'transform 0.1s ease',
  },
  footerText: {
    marginTop: '25px',
    color: '#63806a',
    fontSize: '14px',
  },
  footerLink: {
    color: '#10b981',
    fontWeight: '600',
    textDecoration: 'none',
  }
};